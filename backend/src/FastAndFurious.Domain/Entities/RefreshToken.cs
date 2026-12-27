namespace FastAndFurious.Domain.Entities;

public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid FamilyId { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Guid? ReplacedById { get; set; }

    public Usuario? Usuario { get; set; }

    public bool IsActive(DateTime utcNow) =>
        RevokedAtUtc is null && utcNow < ExpiresAtUtc;
}
