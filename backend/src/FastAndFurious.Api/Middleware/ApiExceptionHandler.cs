using System.Text.Json;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace FastAndFurious.Api.Middleware;

/// <summary>Traduce excepciones de dominio, contrato y seguridad al Response Pattern.</summary>
public sealed class ApiExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ApiExceptionHandler> _logger;
    private readonly IAuthAuditLog _audit;
    private readonly TimeProvider _timeProvider;

    /// <summary>Crea el manejador global con log de aplicación y auditoría de autenticación.</summary>
    public ApiExceptionHandler(ILogger<ApiExceptionHandler> logger, IAuthAuditLog audit, TimeProvider timeProvider)
    {
        _logger = logger;
        _audit = audit;
        _timeProvider = timeProvider;
    }

    /// <summary>Escribe la respuesta JSON envuelta y registra la excepción. Siempre marca el error como manejado.</summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, message, errors) = Map(exception);
        _logger.LogError(exception, "Excepción no controlada traducida a {Status}", status);

        await _audit.WriteAsync(new AuthAuditEntry
        {
            TimestampUtc = _timeProvider.GetUtcNow().UtcDateTime,
            EventType = "exception",
            Ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            Detail = exception.GetType().Name
        }, cancellationToken);

        httpContext.Response.StatusCode = status;
        httpContext.Response.ContentType = "application/json";
        await httpContext.Response.WriteAsJsonAsync(ApiResponse.Fail(status, message, errors), cancellationToken);
        return true;
    }

    private static (int Status, string Message, IReadOnlyList<string> Errors) Map(Exception exception) =>
        exception switch
        {
            ContractValidationException c => (StatusCodes.Status400BadRequest, c.Message, c.Errors),
            BusinessRuleException b => (StatusCodes.Status422UnprocessableEntity, b.Message, [b.Code, b.Message]),
            ResourceNotFoundException n => (StatusCodes.Status404NotFound, n.Message, [n.Code]),
            UnauthorizedException u => (StatusCodes.Status401Unauthorized, u.Message, [u.Code]),
            UserBlockedException ub => (StatusCodes.Status403Forbidden, ub.Message, ["USER_BLOCKED"]),
            BadHttpRequestException bad => (StatusCodes.Status400BadRequest, "La solicitud no cumple el contrato.", [bad.Message]),
            JsonException json => (StatusCodes.Status400BadRequest, "La solicitud no cumple el contrato.", [json.Message]),
            _ => (StatusCodes.Status500InternalServerError, "Error interno.", ["INTERNAL_ERROR"])
        };
}
