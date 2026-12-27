using FastAndFurious.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FastAndFurious.Infrastructure.Persistence.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserName).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => x.UserName).IsUnique();
        builder.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        builder.Property(x => x.BlockedAtUtc).HasColumnType("datetime2");
        builder.Property(x => x.FailedWindowStartUtc).HasColumnType("datetime2");
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.FamilyId);
        builder.Property(x => x.ExpiresAtUtc).HasColumnType("datetime2");
        builder.Property(x => x.RevokedAtUtc).HasColumnType("datetime2");
        builder.HasOne(x => x.Usuario)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CiudadConfiguration : IEntityTypeConfiguration<Ciudad>
{
    public void Configure(EntityTypeBuilder<Ciudad> builder)
    {
        builder.ToTable("Ciudades");
        builder.HasKey(x => x.Codigo);
        builder.Property(x => x.Codigo).HasMaxLength(16);
        builder.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Departamento).HasMaxLength(80).IsRequired();
    }
}

public sealed class ParametroConfiguration : IEntityTypeConfiguration<Parametro>
{
    public void Configure(EntityTypeBuilder<Parametro> builder)
    {
        builder.ToTable("Parametros");
        builder.HasKey(x => x.Clave);
        builder.Property(x => x.Clave).HasMaxLength(64);
        builder.Property(x => x.Valor).HasPrecision(18, 6);
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetime2");
    }
}

public sealed class RangoValorDeclaradoConfiguration : IEntityTypeConfiguration<RangoValorDeclarado>
{
    public void Configure(EntityTypeBuilder<RangoValorDeclarado> builder)
    {
        builder.ToTable("RangosValorDeclarado");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.MinExclusive).HasPrecision(18, 2);
        builder.Property(x => x.MaxInclusive).HasPrecision(18, 2);
        builder.Property(x => x.Rate).HasPrecision(9, 6);
    }
}

public sealed class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("Ventas");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.RemittanceNumber).IsUnique();
        builder.Property(x => x.OrigenCiudadCodigo).HasMaxLength(16).IsRequired();
        builder.Property(x => x.DestinoCiudadCodigo).HasMaxLength(16).IsRequired();
        builder.Property(x => x.RemitenteJson).IsRequired();
        builder.Property(x => x.DestinatarioJson).IsRequired();
        builder.Property(x => x.LargoM).HasPrecision(18, 3);
        builder.Property(x => x.AnchoM).HasPrecision(18, 3);
        builder.Property(x => x.AltoM).HasPrecision(18, 3);
        builder.Property(x => x.VolumenM3).HasPrecision(18, 9);
        builder.Property(x => x.PesoKg).HasPrecision(18, 3);
        builder.Property(x => x.ValorDeclarado).HasPrecision(18, 0);
        builder.Property(x => x.SoldAtUtc).HasColumnType("datetime2");
        builder.HasOne(x => x.Usuario).WithMany(x => x.Ventas).HasForeignKey(x => x.UsuarioId);
        builder.HasOne(x => x.OrigenCiudad).WithMany().HasForeignKey(x => x.OrigenCiudadCodigo).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DestinoCiudad).WithMany().HasForeignKey(x => x.DestinoCiudadCodigo).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Liquidacion).WithOne(x => x.Venta).HasForeignKey<Liquidacion>(x => x.VentaId);
    }
}

public sealed class LiquidacionConfiguration : IEntityTypeConfiguration<Liquidacion>
{
    public void Configure(EntityTypeBuilder<Liquidacion> builder)
    {
        builder.ToTable("Liquidaciones");
        builder.HasKey(x => x.VentaId);
        builder.Property(x => x.ValorBruto).HasPrecision(18, 2);
        builder.Property(x => x.PorcentajeDeclarado).HasPrecision(9, 6);
        builder.Property(x => x.CargoDeclarado).HasPrecision(18, 2);
        builder.Property(x => x.Subtotal).HasPrecision(18, 2);
        builder.Property(x => x.Iva).HasPrecision(18, 2);
        builder.Property(x => x.Total).HasPrecision(18, 2);
    }
}
