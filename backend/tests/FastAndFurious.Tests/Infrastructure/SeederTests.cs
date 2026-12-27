using FastAndFurious.Domain.Entities;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Seed;
using FastAndFurious.Tests.Fakes;
using Microsoft.EntityFrameworkCore;

namespace FastAndFurious.Tests.Infrastructure;

[TestFixture]
public sealed class SeederTests
{
    [Test]
    [Category("Oficial")]
    public async Task Seed_DoesNotOverwriteModifiedParameter()
    {
        await using var db = CreateDb();
        var seeder = new DataSeeder(db, new FakePasswordHasher(), new FakeClock());
        await seeder.SeedAsync(CancellationToken.None);

        var iva = await db.Parametros.SingleAsync(p => p.Clave == "IvaTasa");
        iva.Valor = 0.05m;
        await db.SaveChangesAsync();

        await seeder.SeedAsync(CancellationToken.None);

        var reloaded = await db.Parametros.SingleAsync(p => p.Clave == "IvaTasa");
        Assert.That(reloaded.Valor, Is.EqualTo(0.05m));
    }

    [Test]
    public async Task Seed_SecondRun_DoesNotDuplicateUserOrCities()
    {
        await using var db = CreateDb();
        var seeder = new DataSeeder(db, new FakePasswordHasher(), new FakeClock());
        await seeder.SeedAsync(CancellationToken.None);
        await seeder.SeedAsync(CancellationToken.None);

        Assert.That(await db.Usuarios.CountAsync(), Is.EqualTo(1));
        Assert.That(await db.Ciudades.CountAsync(), Is.EqualTo(32));
        Assert.That(await db.Parametros.CountAsync(), Is.EqualTo(6));
        Assert.That(await db.RangosValorDeclarado.CountAsync(), Is.EqualTo(5));
    }

    [Test]
    public async Task Seed_InsertsPasswordHasherCompatibleHash()
    {
        await using var db = CreateDb();
        var hasher = new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher();
        var seeder = new DataSeeder(db, hasher, TimeProvider.System);
        await seeder.SeedAsync(CancellationToken.None);

        var user = await db.Usuarios.SingleAsync();
        Assert.That(hasher.Verify(user.PasswordHash, SeedCatalog.DefaultPassword), Is.True);
        Assert.That(user.PasswordHash, Does.Not.Contain(SeedCatalog.DefaultPassword));
    }

    private static FastAndFuriousDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FastAndFuriousDbContext(options);
    }
}
