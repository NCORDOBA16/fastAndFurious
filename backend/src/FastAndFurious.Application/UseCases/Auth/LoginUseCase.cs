using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FluentValidation;

namespace FastAndFurious.Application.UseCases.Auth;

public sealed class LoginUseCase : IUseCase<LoginCommand, AuthIssueResult>
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan BlockDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshLifetime = TimeSpan.FromHours(8);

    private readonly IUsuarioRepository _usuarios;
    private readonly IRefreshTokenStore _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IRefreshTokenHasher _refreshHasher;
    private readonly IJwtTokenService _jwt;
    private readonly IAuthAuditLog _audit;
    private readonly IValidator<LoginRequest> _validator;
    private readonly TimeProvider _timeProvider;

    public LoginUseCase(
        IUsuarioRepository usuarios,
        IRefreshTokenStore refreshTokens,
        IPasswordHasher passwordHasher,
        IRefreshTokenHasher refreshHasher,
        IJwtTokenService jwt,
        IAuthAuditLog audit,
        IValidator<LoginRequest> validator,
        TimeProvider timeProvider)
    {
        _usuarios = usuarios;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _refreshHasher = refreshHasher;
        _jwt = jwt;
        _audit = audit;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<AuthIssueResult> ExecuteAsync(LoginCommand request, CancellationToken ct)
    {
        await _validator.EnsureValidAsync(request.Request, ct);
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        var user = await _usuarios.FindByUserNameAsync(request.Request.UserName, ct);

        if (user is null)
        {
            await _audit.WriteAsync(Entry(utcNow, "login_failed", request.Context.Ip, request.Request.UserName, "unknown_user"), ct);
            throw new UnauthorizedException();
        }

        user.UnblockIfExpired(utcNow, BlockDuration);
        if (user.IsCurrentlyBlocked(utcNow, BlockDuration))
        {
            await _usuarios.SaveAsync(user, ct);
            await _audit.WriteAsync(Entry(utcNow, "user_blocked", request.Context.Ip, user.UserName, "blocked"), ct);
            throw new UserBlockedException();
        }

        if (!_passwordHasher.Verify(user.PasswordHash, request.Request.Password))
        {
            user.RegisterFailedLogin(utcNow, MaxFailedAttempts, FailureWindow);
            await _usuarios.SaveAsync(user, ct);
            if (user.IsCurrentlyBlocked(utcNow, BlockDuration))
            {
                await _audit.WriteAsync(Entry(utcNow, "user_blocked", request.Context.Ip, user.UserName, "max_failed_attempts"), ct);
                throw new UserBlockedException();
            }

            await _audit.WriteAsync(Entry(utcNow, "login_failed", request.Context.Ip, user.UserName, "invalid_password"), ct);
            throw new UnauthorizedException();
        }

        user.RegisterSuccessfulLogin();
        await _usuarios.SaveAsync(user, ct);

        var issued = await IssueTokensAsync(user, utcNow, Guid.NewGuid(), ct);
        await _audit.WriteAsync(Entry(utcNow, "login_success", request.Context.Ip, user.UserName, null), ct);
        return issued;
    }

    internal async Task<AuthIssueResult> IssueTokensAsync(Usuario user, DateTime utcNow, Guid familyId, CancellationToken ct)
    {
        var raw = _refreshHasher.CreateRawToken();
        var refresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            TokenHash = _refreshHasher.Hash(raw),
            FamilyId = familyId,
            ExpiresAtUtc = utcNow.Add(RefreshLifetime)
        };
        await _refreshTokens.AddAsync(refresh, ct);

        var access = _jwt.CreateAccessToken(user, utcNow);
        var response = new LoginResponse(access, _jwt.AccessTokenMinutes * 60, user.UserName, "Bearer");
        return new AuthIssueResult(response, raw, refresh.ExpiresAtUtc);
    }

    private static AuthAuditEntry Entry(DateTime utcNow, string eventType, string ip, string? userName, string? detail) => new()
    {
        TimestampUtc = utcNow,
        EventType = eventType,
        Ip = ip,
        UserName = userName,
        Detail = detail
    };
}
