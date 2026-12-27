namespace FastAndFurious.Domain.Entities;

public sealed class Liquidacion
{
    public Guid VentaId { get; set; }
    public decimal ValorBruto { get; set; }
    public decimal PorcentajeDeclarado { get; set; }
    public decimal CargoDeclarado { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Iva { get; set; }
    public decimal Total { get; set; }

    public Venta? Venta { get; set; }
}
