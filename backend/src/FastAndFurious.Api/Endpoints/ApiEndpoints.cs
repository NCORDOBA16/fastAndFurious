using System.Security.Claims;
using FastAndFurious.Api.Auth;
using FastAndFurious.Api.Middleware;
using FastAndFurious.Api.Resilience;
using FastAndFurious.Application;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace FastAndFurious.Api.Endpoints;

/// <summary>Mapea los endpoints HTTP de autenticación, catálogos, ventas y reporte.</summary>
public static class ApiEndpoints
{
    /// <summary>Registra todas las rutas de la API con documentación OpenAPI y el Response Pattern.</summary>
    public static void MapApiEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/login", async (
                LoginRequest body,
                HttpContext http,
                AuthRetryPipeline retry,
                IUseCase<LoginCommand, AuthIssueResult> useCase,
                CancellationToken ct) =>
            {
                var result = await retry.ExecuteAsync(
                    token => useCase.ExecuteAsync(new LoginCommand(body, Context(http)), token),
                    ct);
                RefreshCookie.Append(http.Response, result.RefreshTokenRaw, result.RefreshExpiresAtUtc);
                return ResponsePatternResults.Ok(result.Response, "Autenticado");
            })
            .AllowAnonymous()
            .WithName("Login")
            .WithSummary("Iniciar sesión")
            .WithDescription("Valida usuario y contraseña. Devuelve el access token en data y el refresh en cookie HttpOnly. 401 credenciales inválidas. 403 USER_BLOCKED.")
            .Produces<ApiResponse<LoginResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse>(StatusCodes.Status403Forbidden);

        auth.MapPost("/refresh", async (
                HttpContext http,
                AuthRetryPipeline retry,
                IUseCase<RefreshCommand, AuthIssueResult> useCase,
                CancellationToken ct) =>
            {
                var result = await retry.ExecuteAsync(
                    token => useCase.ExecuteAsync(new RefreshCommand(Context(http)), token),
                    ct);
                RefreshCookie.Append(http.Response, result.RefreshTokenRaw, result.RefreshExpiresAtUtc);
                return ResponsePatternResults.Ok(result.Response, "Sesión renovada");
            })
            .AllowAnonymous()
            .WithName("Refresh")
            .WithSummary("Renovar access token")
            .WithDescription("Rota el refresh de un solo uso leído de la cookie HttpOnly. El reuso revoca la familia.")
            .Produces<ApiResponse<LoginResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse>(StatusCodes.Status403Forbidden);

        auth.MapPost("/logout", async (
                HttpContext http,
                AuthRetryPipeline retry,
                IUseCase<LogoutCommand, bool> useCase,
                CancellationToken ct) =>
            {
                var userId = GetUserId(http.User);
                await retry.ExecuteAsync(
                    token => useCase.ExecuteAsync(new LogoutCommand(userId, Context(http)), token),
                    ct);
                RefreshCookie.Clear(http.Response);
                return ResponsePatternResults.Ok(true, "Sesión cerrada");
            })
            .RequireAuthorization()
            .WithName("Logout")
            .WithSummary("Cerrar sesión")
            .WithDescription("Revoca el refresh persistido y borra la cookie.")
            .Produces<ApiResponse<bool>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/ciudades", async (
                IUseCase<EmptyRequest, IReadOnlyList<CiudadResponse>> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(new EmptyRequest(), ct);
                return ResponsePatternResults.Ok(data);
            })
            .RequireAuthorization()
            .WithName("ListarCiudades")
            .WithTags("Catalogos")
            .WithSummary("Catálogo de ciudades")
            .WithDescription("Devuelve las 32 capitales departamentales. Requiere Bearer.")
            .Produces<ApiResponse<IReadOnlyList<CiudadResponse>>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/parametros", async (
                IUseCase<EmptyRequest, ParametrosCatalogResponse> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(new EmptyRequest(), ct);
                return ResponsePatternResults.Ok(data);
            })
            .RequireAuthorization()
            .WithName("ListarParametros")
            .WithTags("Catalogos")
            .WithSummary("Parámetros vigentes")
            .WithDescription("Tarifas, rangos, topes e IVA leídos de base de datos. Requiere Bearer.")
            .Produces<ApiResponse<ParametrosCatalogResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized);

        app.MapPost("/api/cotizaciones", async (
                CotizacionRequest body,
                IUseCase<CotizacionRequest, LiquidacionResponse> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(body, ct);
                return ResponsePatternResults.Ok(data, "Cotización calculada");
            })
            .RequireAuthorization()
            .WithName("Cotizar")
            .WithTags("Ventas")
            .WithSummary("Cotizar envío")
            .WithDescription("Liquidación de solo lectura. Recalcula en dominio con parámetros de BD. 400 contrato. 422 tope de valor o volumen.")
            .Produces<ApiResponse<LiquidacionResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse>(StatusCodes.Status422UnprocessableEntity);

        app.MapPost("/api/ventas", async (
                RegistrarVentaRequest body,
                HttpContext http,
                IUseCase<RegistrarVentaCommand, VentaResponse> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(new RegistrarVentaCommand(body, GetUserId(http.User)), ct);
                return Results.Json(
                    ApiResponse<VentaResponse>.Ok(data, "Venta registrada", StatusCodes.Status201Created),
                    statusCode: StatusCodes.Status201Created);
            })
            .RequireAuthorization()
            .WithName("RegistrarVenta")
            .WithTags("Ventas")
            .WithSummary("Registrar venta")
            .WithDescription("Ignora totales del cliente, recalcula, asigna SEQUENCE y persiste. Un rechazo no consume consecutivo. Publica venta-registrada sin esperar PDF/DIAN.")
            .Produces<ApiResponse<VentaResponse>>(StatusCodes.Status201Created)
            .Produces<ApiResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse>(StatusCodes.Status422UnprocessableEntity);

        app.MapGet("/api/ventas", async (
                [FromQuery] int page,
                [FromQuery] int pageSize,
                [FromQuery] long? remesa,
                IUseCase<ListarVentasRequest, PagedVentasResponse> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(new ListarVentasRequest(page == 0 ? 1 : page, pageSize == 0 ? 10 : pageSize, remesa), ct);
                return ResponsePatternResults.Ok(data);
            })
            .RequireAuthorization()
            .WithName("ListarVentas")
            .WithTags("Reportes")
            .WithSummary("Reporte de ventas")
            .WithDescription("Grid paginado con filtro opcional por número de remesa. Requiere Bearer.")
            .Produces<ApiResponse<PagedVentasResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized);

        app.MapGet("/api/ventas/{id:guid}", async (
                Guid id,
                IUseCase<Guid, VentaResponse> useCase,
                CancellationToken ct) =>
            {
                var data = await useCase.ExecuteAsync(id, ct);
                return ResponsePatternResults.Ok(data);
            })
            .RequireAuthorization()
            .WithName("ObtenerVenta")
            .WithTags("Reportes")
            .WithSummary("Obtener venta para reimpresión")
            .WithDescription("Lee la venta persistida para reimprimir guía y factura. 404 si no existe.")
            .Produces<ApiResponse<VentaResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiResponse>(StatusCodes.Status404NotFound);
    }

    private static AuthContext Context(HttpContext http) =>
        new(http.Connection.RemoteIpAddress?.ToString() ?? "unknown", RefreshCookie.Read(http.Request));

    private static Guid GetUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
        {
            throw new UnauthorizedException("Token sin sujeto.");
        }

        return id;
    }
}
