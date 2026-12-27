namespace FastAndFurious.Domain.Entities;

public sealed class RangoValorDeclarado
{
    public int Id { get; set; }
    public decimal MinExclusive { get; set; }
    public decimal MaxInclusive { get; set; }
    public decimal Rate { get; set; }
}
