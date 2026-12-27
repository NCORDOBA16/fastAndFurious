using FastAndFurious.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FastAndFurious.Infrastructure.Persistence;

public sealed class FastAndFuriousDbContext : DbContext
{
    public FastAndFuriousDbContext(DbContextOptions<FastAndFuriousDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Ciudad> Ciudades => Set<Ciudad>();
    public DbSet<Parametro> Parametros => Set<Parametro>();
    public DbSet<RangoValorDeclarado> RangosValorDeclarado => Set<RangoValorDeclarado>();
    public DbSet<Venta> Ventas => Set<Venta>();
    public DbSet<Liquidacion> Liquidaciones => Set<Liquidacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FastAndFuriousDbContext).Assembly);
        modelBuilder.HasSequence<long>("RemesaSeq").StartsAt(1000001).IncrementsBy(1);
    }
}
