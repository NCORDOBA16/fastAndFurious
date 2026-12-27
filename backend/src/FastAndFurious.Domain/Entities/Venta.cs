namespace FastAndFurious.Domain.Entities;

public sealed class Venta
{
    public Guid Id { get; set; }
    public long RemittanceNumber { get; set; }
    public Guid UsuarioId { get; set; }
    public string OrigenCiudadCodigo { get; set; } = string.Empty;
    public string DestinoCiudadCodigo { get; set; } = string.Empty;
    public string RemitenteJson { get; set; } = string.Empty;
    public string DestinatarioJson { get; set; } = string.Empty;
    public decimal LargoM { get; set; }
    public decimal AnchoM { get; set; }
    public decimal AltoM { get; set; }
    public decimal VolumenM3 { get; set; }
    public decimal PesoKg { get; set; }
    public decimal ValorDeclarado { get; set; }
    public DateTime SoldAtUtc { get; set; }

    public Usuario? Usuario { get; set; }
    public Ciudad? OrigenCiudad { get; set; }
    public Ciudad? DestinoCiudad { get; set; }
    public Liquidacion? Liquidacion { get; set; }
}
