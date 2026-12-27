using FastAndFurious.Application.Abstractions;
using FastAndFurious.Infrastructure.Events;
using FastAndFurious.Infrastructure.Logging;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Persistence.Repositories;
using FastAndFurious.Infrastructure.Readiness;
using FastAndFurious.Infrastructure.Saga;
using FastAndFurious.Infrastructure.Security;
using FastAndFurious.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FastAndFurious.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, JwtOptions jwtOptions)
    {
        services.AddDbContext<FastAndFuriousDbContext>(options => options.UseSqlServer(connectionString));
        services.AddSingleton(jwtOptions);
        services.AddSingleton<IReadinessState, ReadinessState>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<IRefreshTokenHasher, Sha256RefreshTokenHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IAuthAuditLog, AuthAuditLog>();
        services.AddSingleton<LocalSagaQueue>();
        services.AddSingleton<ISagaStore, FileSagaStore>();
        services.AddSingleton<LocalSagaProcessor>();
        services.AddHostedService<LocalSagaWorker>();
        services.AddSingleton<IEventPublisher, LocalEventPublisher>();

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<IParametrosRepository, ParametrosRepository>();
        services.AddScoped<ICiudadRepository, CiudadRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IRemesaSequence, RemesaSequence>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<DataSeeder>();
        services.AddScoped<StartupVerifier>();
        services.AddSingleton<DatabaseInitializer>();
        return services;
    }
}
