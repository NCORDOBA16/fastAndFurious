namespace FastAndFurious.Domain.Settlement;

public sealed class TariffParameters
{
    public required decimal TarifaBase { get; init; }
    public required decimal PesoBaseKg { get; init; }
    public required decimal ValorKgAdicional { get; init; }
    public required decimal TopeValorDeclarado { get; init; }
    public required decimal TopeVolumenM3 { get; init; }
    public required decimal IvaTasa { get; init; }
    public required IReadOnlyList<DeclaredValueRange> Ranges { get; init; }
}

public sealed class DeclaredValueRange
{
    public required decimal MinExclusive { get; init; }
    public required decimal MaxInclusive { get; init; }
    public required decimal Rate { get; init; }
}
