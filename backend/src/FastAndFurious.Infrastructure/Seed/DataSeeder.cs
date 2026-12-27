using FastAndFurious.Application.Abstractions;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FastAndFurious.Infrastructure.Seed;

public sealed class DataSeeder
{
    private readonly FastAndFuriousDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public DataSeeder(FastAndFuriousDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        await SeedUserAsync(ct);
        await SeedCitiesAsync(ct);
        await SeedParametersAsync(ct);
        await SeedRangesAsync(ct);
        await _db.SaveChangesAsync(ct);
    }

    private async Task SeedUserAsync(CancellationToken ct)
    {
        var userName = Environment.GetEnvironmentVariable("SEED_USERNAME") ?? SeedCatalog.DefaultUserName;
        var password = Environment.GetEnvironmentVariable("SEED_PASSWORD") ?? SeedCatalog.DefaultPassword;
        var exists = await _db.Usuarios.AnyAsync(u => u.UserName == userName, ct);
        if (exists)
        {
            return;
        }

        _db.Usuarios.Add(new Usuario
        {
            Id = Guid.NewGuid(),
            UserName = userName,
            PasswordHash = _passwordHasher.Hash(password),
            IsBlocked = false,
            FailedLoginCount = 0
        });
    }

    private async Task SeedCitiesAsync(CancellationToken ct)
    {
        var existing = await _db.Ciudades.Select(c => c.Codigo).ToListAsync(ct);
        var existingSet = existing.ToHashSet(StringComparer.Ordinal);
        foreach (var city in SeedCatalog.Ciudades)
        {
            if (existingSet.Contains(city.Codigo))
            {
                continue;
            }

            _db.Ciudades.Add(new Ciudad
            {
                Codigo = city.Codigo,
                Nombre = city.Nombre,
                Departamento = city.Departamento
            });
        }
    }

    private async Task SeedParametersAsync(CancellationToken ct)
    {
        var existing = await _db.Parametros.Select(p => p.Clave).ToListAsync(ct);
        var existingSet = existing.ToHashSet(StringComparer.Ordinal);
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        foreach (var pair in SeedCatalog.Parametros)
        {
            if (existingSet.Contains(pair.Key))
            {
                continue;
            }

            _db.Parametros.Add(new Parametro
            {
                Clave = pair.Key,
                Valor = pair.Value,
                UpdatedAtUtc = utcNow
            });
        }
    }

    private async Task SeedRangesAsync(CancellationToken ct)
    {
        if (await _db.RangosValorDeclarado.AnyAsync(ct))
        {
            return;
        }

        foreach (var range in SeedCatalog.Rangos)
        {
            _db.RangosValorDeclarado.Add(new RangoValorDeclarado
            {
                MinExclusive = range.MinExclusive,
                MaxInclusive = range.MaxInclusive,
                Rate = range.Rate
            });
        }
    }
}
