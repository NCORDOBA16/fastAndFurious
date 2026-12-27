using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.Mapping;
using FastAndFurious.Application.UseCases.Auth;
using FastAndFurious.Application.UseCases.Catalogs;
using FastAndFurious.Application.UseCases.Sales;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Settlement;
using FluentValidation;
using Mapster;
using MapsterMapper;
using Microsoft.Extensions.DependencyInjection;

namespace FastAndFurious.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;
        MappingConfig.Register(config);
        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        services.AddSingleton<SettlementService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IValidator<CotizacionRequest>, CotizacionRequestValidator>();
        services.AddScoped<IValidator<RegistrarVentaRequest>, RegistrarVentaRequestValidator>();
        services.AddScoped<IValidator<ListarVentasRequest>, ListarVentasRequestValidator>();

        services.AddScoped<IUseCase<LoginCommand, AuthIssueResult>, LoginUseCase>();
        services.AddScoped<IUseCase<RefreshCommand, AuthIssueResult>, RefreshUseCase>();
        services.AddScoped<IUseCase<LogoutCommand, bool>, LogoutUseCase>();
        services.AddScoped<IUseCase<EmptyRequest, IReadOnlyList<CiudadResponse>>, ListarCiudadesUseCase>();
        services.AddScoped<IUseCase<EmptyRequest, ParametrosCatalogResponse>, ListarParametrosUseCase>();
        services.AddScoped<IUseCase<CotizacionRequest, LiquidacionResponse>, CotizarUseCase>();
        services.AddScoped<IUseCase<RegistrarVentaCommand, VentaResponse>, RegistrarVentaUseCase>();
        services.AddScoped<IUseCase<ListarVentasRequest, PagedVentasResponse>, ListarVentasUseCase>();
        services.AddScoped<IUseCase<Guid, VentaResponse>, ObtenerVentaUseCase>();

        return services;
    }
}

public sealed record EmptyRequest;

public sealed record LoginCommand(LoginRequest Request, AuthContext Context);

public sealed record RefreshCommand(AuthContext Context);

public sealed record LogoutCommand(Guid UsuarioId, AuthContext Context);

public sealed record RegistrarVentaCommand(RegistrarVentaRequest Request, Guid UsuarioId);
