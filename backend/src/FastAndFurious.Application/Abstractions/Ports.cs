using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Settlement;

namespace FastAndFurious.Application.Abstractions;

public interface IUsuarioRepository
{
    Task<Usuario?> FindByUserNameAsync(string userName, CancellationToken ct);
    Task<Usuario?> FindByIdAsync(Guid id, CancellationToken ct);
    Task SaveAsync(Usuario usuario, CancellationToken ct);
}

public interface IRefreshTokenStore
{
    Task AddAsync(RefreshToken token, CancellationToken ct);
    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct);
    Task RevokeFamilyAsync(Guid familyId, DateTime utcNow, CancellationToken ct);
    Task SaveAsync(RefreshToken token, CancellationToken ct);
}

public interface IParametrosRepository
{
    Task<TariffParameters> GetTariffParametersAsync(CancellationToken ct);
    Task<IReadOnlyList<Parametro>> ListAsync(CancellationToken ct);
    Task<IReadOnlyList<RangoValorDeclarado>> ListRangesAsync(CancellationToken ct);
}

public interface ICiudadRepository
{
    Task<IReadOnlyList<Ciudad>> ListAsync(CancellationToken ct);
    Task<Ciudad?> FindByCodigoAsync(string codigo, CancellationToken ct);
}

public interface IVentaRepository
{
    Task AddAsync(Venta venta, CancellationToken ct);
    Task<Venta?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<Venta> Items, int Total)> ListAsync(int page, int pageSize, long? remesa, CancellationToken ct);
}

public interface IRemesaSequence
{
    Task<long> NextAsync(CancellationToken ct);
}

public interface IUnitOfWork
{
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct);
}

public interface IJwtTokenService
{
    string CreateAccessToken(Usuario usuario, DateTime utcNow);
    int AccessTokenMinutes { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string hash, string password);
}

public interface IRefreshTokenHasher
{
    string Hash(string token);
    string CreateRawToken();
}

public interface IAuthAuditLog
{
    Task WriteAsync(AuthAuditEntry entry, CancellationToken ct);
}

public sealed class AuthAuditEntry
{
    public required DateTime TimestampUtc { get; init; }
    public required string EventType { get; init; }
    public required string Ip { get; init; }
    public string? UserName { get; init; }
    public string? Detail { get; init; }
}

public interface IEventPublisher
{
    Task PublishVentaRegistradaAsync(VentaRegistradaEvent payload, CancellationToken ct);
}

public sealed class VentaRegistradaEvent
{
    public required Guid VentaId { get; init; }
    public required long RemittanceNumber { get; init; }
    public required DateTime SoldAtUtc { get; init; }
}

public interface IReadinessState
{
    bool IsReady { get; }
    string? FailureReason { get; }
    void MarkReady();
    void MarkFailed(string reason);
}
