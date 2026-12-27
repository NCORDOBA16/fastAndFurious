namespace FastAndFurious.Domain.Settlement;

public sealed class SettlementRequest
{
    public required decimal LengthM { get; init; }
    public required decimal WidthM { get; init; }
    public required decimal HeightM { get; init; }
    public required decimal WeightKg { get; init; }
    public required decimal DeclaredValue { get; init; }
}

public sealed class SettlementResult
{
    public required decimal VolumeM3 { get; init; }
    public required decimal ValorBruto { get; init; }
    public required decimal PorcentajeDeclarado { get; init; }
    public required decimal CargoDeclarado { get; init; }
    public required decimal Subtotal { get; init; }
    public required decimal Iva { get; init; }
    public required decimal Total { get; init; }
}
