using FastAndFurious.Application.Abstractions;
using FastAndFurious.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FastAndFurious.Infrastructure.Seed;

public sealed class DatabaseInitializer
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IReadinessState _readiness;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IServiceScopeFactory scopeFactory,
        IReadinessState readiness,
        ILogger<DatabaseInitializer> logger)
    {
        _scopeFactory = scopeFactory;
        _readiness = readiness;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct)
    {
        try
        {
            await WaitForSqlServerAsync(ct);

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FastAndFuriousDbContext>();
            await db.Database.MigrateAsync(ct);

            var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
            await seeder.SeedAsync(ct);

            var verifier = scope.ServiceProvider.GetRequiredService<StartupVerifier>();
            await verifier.VerifyAsync(ct);

            _readiness.MarkReady();
            _logger.LogInformation("Migraciones, seed y verificación completados.");
        }
        catch (Exception ex)
        {
            _readiness.MarkFailed(ex.Message);
            _logger.LogError(ex, "La API no puede quedar lista: falló migrate/seed/verify.");
            throw;
        }
    }

    private async Task WaitForSqlServerAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FastAndFuriousDbContext>();
        var masterConnection = new SqlConnectionStringBuilder(db.Database.GetConnectionString())
        {
            InitialCatalog = "master"
        }.ConnectionString;

        const int maxAttempts = 30;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await using var connection = new SqlConnection(masterConnection);
                await connection.OpenAsync(ct);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                _logger.LogWarning(ex, "SQL Server aún no responde (intento {Attempt}/{Max}).", attempt, maxAttempts);
            }

            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }

        throw new InvalidOperationException("SQL Server no respondió a tiempo.");
    }
}
