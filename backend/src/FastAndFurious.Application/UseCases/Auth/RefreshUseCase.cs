using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;

namespace FastAndFurious.Application.UseCases.Auth;

public sealed class RefreshUseCase : IUseCase<RefreshCommand, AuthIssueResult>
{
    private readonly IRefreshTokenStore _refreshTokens;
    private readonly IUsuarioRepository _usuarios;
    private readonly IRefreshTokenHasher _refreshHasher;
    private readonly IJwtTokenService _jwt;
    private readonly IAuthAuditLog _audit;
    private readonly TimeProvider _timeProvider;

    public RefreshUseCase(
        IRefreshTokenStore refreshTokens,
        IUsuarioRepository usuarios,
        IRefreshTokenHasher refreshHasher,
        IJwtTokenService jwt,
        IAuthAuditLog audit,
        TimeProvider timeProvider)
    {
        _refreshTokens = refreshTokens;
        _usuarios = usuarios;
        _refreshHasher = refreshHasher;
        _jwt = jwt;
        _audit = audit;
        _timeProvider = timeProvider;
    }

    public async Task<AuthIssueResult> ExecuteAsync(RefreshCommand request, CancellationToken ct)
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        if (string.IsNullOrWhiteSpace(request.Context.RefreshToken))
        {
            await Audit(utcNow, request.Context.Ip, null, "missing_refresh", ct);
            throw new UnauthorizedException("Refresh token ausente.");
        }

        var hash = _refreshHasher.Hash(request.Context.RefreshToken);
        var stored = await _refreshTokens.FindByHashAsync(hash, ct);
        if (stored is null)
        {
            await Audit(utcNow, request.Context.Ip, null, "unknown_refresh", ct);
            throw new UnauthorizedException("Refresh token inválido.");
        }

        var user = await _usuarios.FindByIdAsync(stored.UsuarioId, ct)
            ?? throw new UnauthorizedException("Refresh token inválido.");

        user.UnblockIfExpired(utcNow, LoginUseCase.BlockDuration);
        if (user.IsCurrentlyBlocked(utcNow, LoginUseCase.BlockDuration))
        {
            await _usuarios.SaveAsync(user, ct);
            await _audit.WriteAsync(new AuthAuditEntry
            {
                TimestampUtc = utcNow,
                EventType = "user_blocked",
                Ip = request.Context.Ip,
                UserName = user.UserName,
                Detail = "blocked_on_refresh"
            }, ct);
            throw new UserBlockedException();
        }

        if (stored.RevokedAtUtc is not null)
        {
            await _refreshTokens.RevokeFamilyAsync(stored.FamilyId, utcNow, ct);
            await Audit(utcNow, request.Context.Ip, user.UserName, "refresh_reuse_family_revoked", ct);
            throw new UnauthorizedException("Refresh token reutilizado.");
        }

        if (!stored.IsActive(utcNow))
        {
            stored.RevokedAtUtc = utcNow;
            await _refreshTokens.SaveAsync(stored, ct);
            await Audit(utcNow, request.Context.Ip, user.UserName, "refresh_expired", ct);
            throw new UnauthorizedException("Refresh token expirado.");
        }

        var raw = _refreshHasher.CreateRawToken();
        var replacement = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            TokenHash = _refreshHasher.Hash(raw),
            FamilyId = stored.FamilyId,
            ExpiresAtUtc = utcNow.Add(LoginUseCase.RefreshLifetime)
        };

        stored.RevokedAtUtc = utcNow;
        stored.ReplacedById = replacement.Id;
        await _refreshTokens.SaveAsync(stored, ct);
        await _refreshTokens.AddAsync(replacement, ct);

        var access = _jwt.CreateAccessToken(user, utcNow);
        await Audit(utcNow, request.Context.Ip, user.UserName, "refresh_success", ct);
        return new AuthIssueResult(
            new Contracts.LoginResponse(access, _jwt.AccessTokenMinutes * 60, user.UserName, "Bearer"),
            raw,
            replacement.ExpiresAtUtc);
    }

    private Task Audit(DateTime utcNow, string ip, string? userName, string detail, CancellationToken ct) =>
        _audit.WriteAsync(new AuthAuditEntry
        {
            TimestampUtc = utcNow,
            EventType = "refresh",
            Ip = ip,
            UserName = userName,
            Detail = detail
        }, ct);
}
