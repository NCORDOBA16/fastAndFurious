using FastAndFurious.Application.Contracts;

namespace FastAndFurious.Api.Middleware;

/// <summary>Fábrica de resultados HTTP que siempre emiten el Response Pattern.</summary>
public static class ResponsePatternResults
{
    /// <summary>Respuesta 200 con datos y mensaje.</summary>
    public static IResult Ok<T>(T data, string message = "OK") =>
        Results.Json(ApiResponse<T>.Ok(data, message, StatusCodes.Status200OK), statusCode: StatusCodes.Status200OK);

    /// <summary>Respuesta 201 con datos y mensaje. El parámetro location se conserva por contrato.</summary>
    public static IResult Created<T>(string location, T data, string message = "Creado") =>
        Results.Json(ApiResponse<T>.Ok(data, message, StatusCodes.Status201Created), statusCode: StatusCodes.Status201Created);

    /// <summary>Respuesta de error con código HTTP, mensaje y lista de errores.</summary>
    public static IResult Fail(int status, string message, IReadOnlyList<string>? errors = null) =>
        Results.Json(ApiResponse.Fail(status, message, errors), statusCode: status);
}
