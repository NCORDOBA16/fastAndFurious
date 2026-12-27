using Ardalis.Specification.EntityFrameworkCore;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Infrastructure.Persistence.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FastAndFurious.Infrastructure.Persistence.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private readonly FastAndFuriousDbContext _db;

    public UsuarioRepository(FastAndFuriousDbContext db) => _db = db;

    public Task<Usuario?> FindByUserNameAsync(string userName, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(u => u.UserName == userName, ct);

    public Task<Usuario?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task SaveAsync(Usuario usuario, CancellationToken ct)
    {
        _db.Usuarios.Update(usuario);
        await _db.SaveChangesAsync(ct);
    }
}

public sealed class RefreshTokenStore : IRefreshTokenStore
{
    private readonly FastAndFuriousDbContext _db;

    public RefreshTokenStore(FastAndFuriousDbContext db) => _db = db;

    public async Task AddAsync(RefreshToken token, CancellationToken ct)
    {
        _db.RefreshTokens.Add(token);
        await _db.SaveChangesAsync(ct);
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken ct) =>
        _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task RevokeFamilyAsync(Guid familyId, DateTime utcNow, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAtUtc == null).ToListAsync(ct);
        foreach (var token in tokens)
        {
            token.RevokedAtUtc = utcNow;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task SaveAsync(RefreshToken token, CancellationToken ct)
    {
        _db.RefreshTokens.Update(token);
        await _db.SaveChangesAsync(ct);
    }
}

public sealed class ParametrosRepository : IParametrosRepository
{
    private readonly FastAndFuriousDbContext _db;

    public ParametrosRepository(FastAndFuriousDbContext db) => _db = db;

    public async Task<TariffParameters> GetTariffParametersAsync(CancellationToken ct)
    {
        var values = await _db.Parametros.AsNoTracking().ToDictionaryAsync(p => p.Clave, p => p.Valor, ct);
        var ranges = await _db.RangosValorDeclarado.AsNoTracking()
            .OrderBy(r => r.MaxInclusive)
            .Select(r => new DeclaredValueRange
            {
                MinExclusive = r.MinExclusive,
                MaxInclusive = r.MaxInclusive,
                Rate = r.Rate
            })
            .ToListAsync(ct);

        return new TariffParameters
        {
            TarifaBase = Require(values, "TarifaBase"),
            PesoBaseKg = Require(values, "PesoBaseKg"),
            ValorKgAdicional = Require(values, "ValorKgAdicional"),
            TopeValorDeclarado = Require(values, "TopeValorDeclarado"),
            TopeVolumenM3 = Require(values, "TopeVolumenM3"),
            IvaTasa = Require(values, "IvaTasa"),
            Ranges = ranges
        };
    }

    public async Task<IReadOnlyList<Parametro>> ListAsync(CancellationToken ct) =>
        await _db.Parametros.AsNoTracking().OrderBy(p => p.Clave).ToListAsync(ct);

    public async Task<IReadOnlyList<RangoValorDeclarado>> ListRangesAsync(CancellationToken ct) =>
        await _db.RangosValorDeclarado.AsNoTracking().OrderBy(r => r.MaxInclusive).ToListAsync(ct);

    private static decimal Require(IReadOnlyDictionary<string, decimal> values, string key) =>
        values.TryGetValue(key, out var value)
            ? value
            : throw new InvalidOperationException($"Falta el parámetro {key}.");
}

public sealed class CiudadRepository : ICiudadRepository
{
    private readonly FastAndFuriousDbContext _db;

    public CiudadRepository(FastAndFuriousDbContext db) => _db = db;

    public async Task<IReadOnlyList<Ciudad>> ListAsync(CancellationToken ct) =>
        await _db.Ciudades.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);

    public Task<Ciudad?> FindByCodigoAsync(string codigo, CancellationToken ct) =>
        _db.Ciudades.AsNoTracking().FirstOrDefaultAsync(c => c.Codigo == codigo, ct);
}

public sealed class VentaRepository : IVentaRepository
{
    private readonly FastAndFuriousDbContext _db;

    public VentaRepository(FastAndFuriousDbContext db) => _db = db;

    public async Task AddAsync(Venta venta, CancellationToken ct)
    {
        _db.Ventas.Add(venta);
        await _db.SaveChangesAsync(ct);
    }

    public Task<Venta?> GetByIdAsync(Guid id, CancellationToken ct) =>
        _db.Ventas.WithSpecification(new VentaByIdSpec(id)).FirstOrDefaultAsync(ct);

    public async Task<(IReadOnlyList<Venta> Items, int Total)> ListAsync(int page, int pageSize, long? remesa, CancellationToken ct)
    {
        var countSpec = new VentasReportCountSpec(remesa);
        var total = await _db.Ventas.WithSpecification(countSpec).CountAsync(ct);
        var items = await _db.Ventas.WithSpecification(new VentasReportSpec(page, pageSize, remesa)).ToListAsync(ct);
        return (items, total);
    }
}

public sealed class RemesaSequence : IRemesaSequence
{
    private readonly FastAndFuriousDbContext _db;

    public RemesaSequence(FastAndFuriousDbContext db) => _db = db;

    public async Task<long> NextAsync(CancellationToken ct)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await _db.Database.OpenConnectionAsync(ct);
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT NEXT VALUE FOR dbo.RemesaSeq";
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        var result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt64(result);
    }
}

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly FastAndFuriousDbContext _db;

    public EfUnitOfWork(FastAndFuriousDbContext db) => _db = db;

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            await action(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}
