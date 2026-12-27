using FastAndFurious.Application.Abstractions;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FastAndFurious.Infrastructure.Seed;

public sealed class StartupVerifier
{
    private readonly FastAndFuriousDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public StartupVerifier(FastAndFuriousDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task VerifyAsync(CancellationToken ct)
    {
        var applied = await _db.Database.GetAppliedMigrationsAsync(ct);
        var latest = applied.LastOrDefault();
        if (string.IsNullOrWhiteSpace(latest))
        {
            throw new StartupVerificationException("No hay migraciones aplicadas en __EFMigrationsHistory.");
        }

        var pending = await _db.Database.GetPendingMigrationsAsync(ct);
        if (pending.Any())
        {
            throw new StartupVerificationException("Quedan migraciones pendientes después de Database.Migrate().");
        }

        var userName = Environment.GetEnvironmentVariable("SEED_USERNAME") ?? SeedCatalog.DefaultUserName;
        var password = Environment.GetEnvironmentVariable("SEED_PASSWORD") ?? SeedCatalog.DefaultPassword;
        var user = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName, ct);
        if (user is null)
        {
            throw new StartupVerificationException("El usuario de prueba no está sembrado.");
        }

        if (!_passwordHasher.Verify(user.PasswordHash, password))
        {
            throw new StartupVerificationException("El hash PasswordHasher del usuario de prueba no verifica.");
        }

        var cityCount = await _db.Ciudades.CountAsync(ct);
        if (cityCount < SeedCatalog.Ciudades.Count)
        {
            throw new StartupVerificationException($"Se esperaban {SeedCatalog.Ciudades.Count} ciudades capitales y hay {cityCount}.");
        }

        foreach (var expected in SeedCatalog.Ciudades)
        {
            var exists = await _db.Ciudades.AnyAsync(c => c.Codigo == expected.Codigo, ct);
            if (!exists)
            {
                throw new StartupVerificationException($"Falta la ciudad {expected.Nombre} ({expected.Codigo}).");
            }
        }

        foreach (var key in SeedCatalog.RequiredParameterKeys)
        {
            var exists = await _db.Parametros.AnyAsync(p => p.Clave == key, ct);
            if (!exists)
            {
                throw new StartupVerificationException($"Falta el parámetro {key}.");
            }
        }

        var rangeCount = await _db.RangosValorDeclarado.CountAsync(ct);
        if (rangeCount < SeedCatalog.Rangos.Count)
        {
            throw new StartupVerificationException("Faltan rangos de valor declarado.");
        }

        if (_db.Database.IsSqlServer())
        {
            var startValue = await _db.Database
                .SqlQueryRaw<long>("SELECT CAST(start_value AS bigint) AS [Value] FROM sys.sequences WHERE name = N'RemesaSeq'")
                .OrderBy(v => v)
                .FirstOrDefaultAsync(ct);

            if (startValue != 1000001)
            {
                throw new StartupVerificationException("La secuencia RemesaSeq no está lista para 1000001.");
            }
        }
    }
}
