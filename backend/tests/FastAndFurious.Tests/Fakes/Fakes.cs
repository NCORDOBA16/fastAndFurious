using FastAndFurious.Application.Abstractions;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Infrastructure.Seed;
using FastAndFurious.Tests.Domain;

namespace FastAndFurious.Tests.Fakes;

internal sealed class FakeClock : TimeProvider
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);
    public override DateTimeOffset GetUtcNow() => new(UtcNow, TimeSpan.Zero);
}

internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hash:{password}";
    public bool Verify(string hash, string password) => hash == $"hash:{password}";
}

internal sealed class FakeRefreshHasher : IRefreshTokenHasher
{
    private int _n;
    public string Hash(string token) => $"h:{token}";
    public string CreateRawToken() => $"raw-{++_n}";
}

internal sealed class FakeJwt : IJwtTokenService
{
    public int AccessTokenMinutes => 15;
    public string CreateAccessToken(Usuario usuario, DateTime utcNow) => $"jwt-{usuario.UserName}";
}

internal sealed class FakeAudit : IAuthAuditLog
{
    public List<AuthAuditEntry> Entries { get; } = [];
    public Task WriteAsync(AuthAuditEntry entry, CancellationToken ct)
    {
        Entries.Add(entry);
        return Task.CompletedTask;
    }
}

internal sealed class FakeUsers : IUsuarioRepository
{
    public List<Usuario> Items { get; } = [];
    public Task<Usuario?> FindByUserNameAsync(string userName, CancellationToken ct) =>
        Task.FromResult(Items.FirstOrDefault(u => u.UserName == userName));
    public Task<Usuario?> FindByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
    public Task SaveAsync(Usuario usuario, CancellationToken ct) => Task.CompletedTask;
}

internal sealed class FakeRefreshStore : IRefreshTokenStore
{
    public List<RefreshToken> Items { get; } = [];
    public Task AddAsync(RefreshToken token, CancellationToken ct)
    {
        Items.Add(token);
        return Task.CompletedTask;
    }
    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct) =>
        Task.FromResult(Items.FirstOrDefault(t => t.TokenHash == tokenHash));
    public Task RevokeFamilyAsync(Guid familyId, DateTime utcNow, CancellationToken ct)
    {
        foreach (var token in Items.Where(t => t.FamilyId == familyId && t.RevokedAtUtc is null))
        {
            token.RevokedAtUtc = utcNow;
        }
        return Task.CompletedTask;
    }
    public Task SaveAsync(RefreshToken token, CancellationToken ct) => Task.CompletedTask;
}

internal sealed class FakeCities : ICiudadRepository
{
    public Task<IReadOnlyList<Ciudad>> ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Ciudad>>(SeedCatalog.Ciudades);
    public Task<Ciudad?> FindByCodigoAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(SeedCatalog.Ciudades.FirstOrDefault(c => c.Codigo == codigo));
}

internal sealed class FakeParams : IParametrosRepository
{
    public TariffParameters Tariffs { get; set; } = SettlementServiceTests.Defaults();
    public Task<TariffParameters> GetTariffParametersAsync(CancellationToken ct) => Task.FromResult(Tariffs);
    public Task<IReadOnlyList<Parametro>> ListAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Parametro>>(SeedCatalog.Parametros.Select(p => new Parametro { Clave = p.Key, Valor = p.Value, UpdatedAtUtc = DateTime.UtcNow }).ToArray());
    public Task<IReadOnlyList<RangoValorDeclarado>> ListRangesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RangoValorDeclarado>>(Tariffs.Ranges.Select((r, i) => new RangoValorDeclarado { Id = i + 1, MinExclusive = r.MinExclusive, MaxInclusive = r.MaxInclusive, Rate = r.Rate }).ToArray());
}

internal sealed class FakeSales : IVentaRepository
{
    public List<Venta> Items { get; } = [];
    public Task AddAsync(Venta venta, CancellationToken ct)
    {
        Items.Add(venta);
        return Task.CompletedTask;
    }
    public Task<Venta?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Items.FirstOrDefault(v => v.Id == id));
    public Task<(IReadOnlyList<Venta> Items, int Total)> ListAsync(int page, int pageSize, long? remesa, CancellationToken ct)
    {
        var query = Items.AsEnumerable();
        if (remesa.HasValue)
        {
            query = query.Where(v => v.RemittanceNumber == remesa);
        }
        var list = query.ToList();
        return Task.FromResult<(IReadOnlyList<Venta>, int)>((list.Skip((page - 1) * pageSize).Take(pageSize).ToArray(), list.Count));
    }
}

internal sealed class FakeSequence : IRemesaSequence
{
    public long Next { get; set; } = 1000001;
    public int Calls { get; private set; }
    public Task<long> NextAsync(CancellationToken ct)
    {
        Calls++;
        return Task.FromResult(Next++);
    }
}

internal sealed class FakeUow : IUnitOfWork
{
    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct) => action(ct);
}

internal sealed class FakePublisher : IEventPublisher
{
    public List<VentaRegistradaEvent> Published { get; } = [];
    public Task PublishVentaRegistradaAsync(VentaRegistradaEvent payload, CancellationToken ct)
    {
        Published.Add(payload);
        return Task.CompletedTask;
    }
}
