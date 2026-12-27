namespace FastAndFurious.Application.Contracts;

/// <summary>Credenciales de inicio de sesión.</summary>
public sealed record LoginRequest
{
    public required string UserName { get; init; }
    public required string Password { get; init; }
}

/// <summary>Token de acceso emitido tras un login o refresh válido.</summary>
public sealed record LoginResponse(string AccessToken, int ExpiresInSeconds, string UserName, string TokenType);

/// <summary>Ciudad capital del catálogo.</summary>
public sealed record CiudadResponse(string Codigo, string Nombre, string Departamento);

/// <summary>Parámetro de negocio vigente.</summary>
public sealed record ParametroResponse(string Clave, decimal Valor, DateTimeOffset UpdatedAtUtc);

/// <summary>Rango de cargo por valor declarado.</summary>
public sealed record RangoValorDeclaradoResponse(int Id, decimal MinExclusive, decimal MaxInclusive, decimal Rate);

/// <summary>Tarifas, rangos, topes e IVA vigentes.</summary>
public sealed record ParametrosCatalogResponse(
    IReadOnlyList<ParametroResponse> Parametros,
    IReadOnlyList<RangoValorDeclaradoResponse> Rangos);

/// <summary>Parte (remitente o destinatario) de un envío.</summary>
public sealed record ParteDto
{
    public required string TipoDocumento { get; init; }
    public required string NumeroDocumento { get; init; }
    public required string PrimerNombre { get; init; }
    public string? SegundoNombre { get; init; }
    public required string PrimerApellido { get; init; }
    public string? SegundoApellido { get; init; }
    public required string Direccion { get; init; }
    public required string Telefono { get; init; }
}

/// <summary>Paquete a liquidar.</summary>
public sealed record PaqueteDto
{
    public required decimal LargoM { get; init; }
    public required decimal AnchoM { get; init; }
    public required decimal AltoM { get; init; }
    public required decimal PesoKg { get; init; }
    public required decimal ValorDeclarado { get; init; }
}

/// <summary>Solicitud de cotización de solo lectura.</summary>
public sealed record CotizacionRequest
{
    public required string OrigenCiudadCodigo { get; init; }
    public required string DestinoCiudadCodigo { get; init; }
    public required ParteDto Remitente { get; init; }
    public required ParteDto Destinatario { get; init; }
    public required PaqueteDto Paquete { get; init; }
}

/// <summary>Resultado de liquidación.</summary>
public sealed record LiquidacionResponse(
    decimal VolumenM3,
    decimal ValorBruto,
    decimal PorcentajeDeclarado,
    decimal CargoDeclarado,
    decimal Subtotal,
    decimal Iva,
    decimal Total);

/// <summary>Solicitud de venta. Los totales del cliente se ignoran.</summary>
public sealed record RegistrarVentaRequest
{
    public required string OrigenCiudadCodigo { get; init; }
    public required string DestinoCiudadCodigo { get; init; }
    public required ParteDto Remitente { get; init; }
    public required ParteDto Destinatario { get; init; }
    public required PaqueteDto Paquete { get; init; }
    public decimal? ValorBruto { get; init; }
    public decimal? CargoDeclarado { get; init; }
    public decimal? Subtotal { get; init; }
    public decimal? Iva { get; init; }
    public decimal? Total { get; init; }
}

/// <summary>Venta persistida para reimpresión o reporte.</summary>
public sealed record VentaResponse(
    Guid Id,
    long RemittanceNumber,
    string OrigenCiudadCodigo,
    string OrigenCiudadNombre,
    string DestinoCiudadCodigo,
    string DestinoCiudadNombre,
    ParteDto Remitente,
    ParteDto Destinatario,
    decimal LargoM,
    decimal AnchoM,
    decimal AltoM,
    decimal VolumenM3,
    decimal PesoKg,
    decimal ValorDeclarado,
    DateTimeOffset SoldAtUtc,
    LiquidacionResponse Liquidacion);

/// <summary>Fila del reporte de ventas.</summary>
public sealed record VentaListItemResponse(
    Guid Id,
    long RemittanceNumber,
    string OrigenCiudadNombre,
    string OrigenDireccion,
    string DestinoCiudadNombre,
    string DestinoDireccion,
    decimal PesoKg,
    decimal ValorDeclarado,
    DateTimeOffset SoldAtUtc,
    decimal Total);

/// <summary>Página del reporte de ventas.</summary>
public sealed record PagedVentasResponse(
    IReadOnlyList<VentaListItemResponse> Items,
    int Page,
    int PageSize,
    int Total);

/// <summary>Consulta paginada del reporte.</summary>
public sealed record ListarVentasRequest(int Page, int PageSize, long? Remesa);

/// <summary>Contexto de autenticación de la petición.</summary>
public sealed record AuthContext(string Ip, string? RefreshToken);

/// <summary>Resultado interno de login o refresh, incluye el refresh en claro para la cookie.</summary>
public sealed record AuthIssueResult(LoginResponse Response, string RefreshTokenRaw, DateTime RefreshExpiresAtUtc);

/// <summary>Estado de readiness.</summary>
public sealed record ReadyResponse(string Status);

/// <summary>Estado de liveness del proceso.</summary>
public sealed record LiveResponse(string Status);

/// <summary>Resultado de un check individual del reporte agregado.</summary>
public sealed record HealthEntryResponse(string Status, string? Description, double DurationMs);

/// <summary>Reporte agregado de salud, incluida la base de datos.</summary>
public sealed record HealthReportResponse(string Status, IReadOnlyDictionary<string, HealthEntryResponse> Entries);
