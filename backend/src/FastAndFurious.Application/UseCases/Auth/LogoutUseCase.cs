using FastAndFurious.Application.Abstractions;
using FastAndFurious.Domain.Exceptions;

namespace FastAndFurious.Application.UseCases.Auth;

public sealed class LogoutUseCase : IUseCase<LogoutCommand, bool>
{
    private readonly IRefreshTokenStore _refreshTokens;
    private readonly IRefreshTokenHasher _refreshHasher;
    private readonly IAuthAuditLog _audit;
    private readonly TimeProvider _timeProvider;

    public LogoutUseCase(
        IRefreshTokenStore refreshTokens,
        IRefreshTokenHasher refreshHasher,
        IAuthAuditLog audit,
        TimeProvider timeProvider)
    {
        _refreshTokens = refreshTokens;
        _refreshHasher = refreshHasher;
        _audit = audit;
        _timeProvider = timeProvider;
    }

    public async Task<bool> ExecuteAsync(LogoutCommand request, CancellationToken ct)
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        if (string.IsNullOrWhiteSpace(request.Context.RefreshToken))
        {
            throw new UnauthorizedException("Refresh token ausente.");
        }

        var stored = await _refreshTokens.FindByHashAsync(_refreshHasher.Hash(request.Context.RefreshToken), ct);
        if (stored is not null && stored.UsuarioId == request.UsuarioId && stored.RevokedAtUtc is null)
        {
            stored.RevokedAtUtc = utcNow;
            await _refreshTokens.SaveAsync(stored, ct);
        }

        await _audit.WriteAsync(new AuthAuditEntry
        {
            TimestampUtc = utcNow,
            EventType = "logout",
            Ip = request.Context.Ip,
            Detail = "revoked"
        }, ct);

        return true;
    }
}
