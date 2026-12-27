namespace FastAndFurious.Application.Contracts;

/// <summary>Envoltorio estándar de todas las respuestas HTTP.</summary>
public sealed class ApiResponse<T>
{
    public IReadOnlyList<string> Errors { get; init; } = [];
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }
    public bool Succeeded { get; init; }
    public int HttpCode { get; init; }

    public static ApiResponse<T> Ok(T data, string message = "OK", int httpCode = 200) => new()
    {
        Errors = [],
        Message = message,
        Data = data,
        Succeeded = true,
        HttpCode = httpCode
    };

    public static ApiResponse<T> Fail(int httpCode, string message, IReadOnlyList<string>? errors = null) => new()
    {
        Errors = errors ?? [message],
        Message = message,
        Data = default,
        Succeeded = false,
        HttpCode = httpCode
    };
}

public sealed class ApiResponse
{
    public IReadOnlyList<string> Errors { get; init; } = [];
    public string Message { get; init; } = string.Empty;
    public object? Data { get; init; }
    public bool Succeeded { get; init; }
    public int HttpCode { get; init; }

    public static ApiResponse Fail(int httpCode, string message, IReadOnlyList<string>? errors = null) => new()
    {
        Errors = errors ?? [message],
        Message = message,
        Data = null,
        Succeeded = false,
        HttpCode = httpCode
    };
}
