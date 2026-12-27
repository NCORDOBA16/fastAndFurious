namespace FastAndFurious.Domain.Entities;

public sealed class Parametro
{
    public string Clave { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
