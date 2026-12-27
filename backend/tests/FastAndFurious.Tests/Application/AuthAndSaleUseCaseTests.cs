using FastAndFurious.Application;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.UseCases.Auth;
using FastAndFurious.Application.UseCases.Sales;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Tests.Fakes;

namespace FastAndFurious.Tests.Application;

[TestFixture]
public sealed class AuthAndSaleUseCaseTests
{
    [Test]
    public async Task Login_ValidCredentials_ReturnsAccessToken()
    {
        var users = SeedUser();
        var sut = CreateLogin(users, new FakeRefreshStore());

        var result = await sut.ExecuteAsync(
            new LoginCommand(new LoginRequest { UserName = "operador", Password = "Operador.2026!" }, new AuthContext("127.0.0.1", null)),
            CancellationToken.None);

        Assert.That(result.Response.AccessToken, Is.EqualTo("jwt-operador"));
        Assert.That(result.RefreshTokenRaw, Is.Not.Empty);
    }

    [Test]
    public async Task Login_InvalidPassword_ThrowsUnauthorized()
    {
        var sut = CreateLogin(SeedUser(), new FakeRefreshStore());

        Assert.That(
            async () => await sut.ExecuteAsync(
                new LoginCommand(new LoginRequest { UserName = "operador", Password = "bad" }, new AuthContext("127.0.0.1", null)),
                CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());
    }

    [Test]
    [Category("Oficial")]
    public async Task Login_FiveFailedAttempts_BlocksUser()
    {
        var users = SeedUser();
        var sut = CreateLogin(users, new FakeRefreshStore());
        var command = new LoginCommand(new LoginRequest { UserName = "operador", Password = "bad" }, new AuthContext("127.0.0.1", null));

        for (var i = 0; i < 4; i++)
        {
            Assert.That(
                async () => await sut.ExecuteAsync(command, CancellationToken.None),
                Throws.TypeOf<UnauthorizedException>());
        }

        Assert.That(
            async () => await sut.ExecuteAsync(command, CancellationToken.None),
            Throws.TypeOf<UserBlockedException>());
        Assert.That(users.Items[0].IsBlocked, Is.True);
    }

    [Test]
    public async Task Refresh_ReusedToken_RevokesFamily()
    {
        var users = SeedUser();
        var store = new FakeRefreshStore();
        var hasher = new FakeRefreshHasher();
        var login = CreateLogin(users, store, hasher);
        var issued = await login.ExecuteAsync(
            new LoginCommand(new LoginRequest { UserName = "operador", Password = "Operador.2026!" }, new AuthContext("127.0.0.1", null)),
            CancellationToken.None);

        var refresh = new RefreshUseCase(store, users, hasher, new FakeJwt(), new FakeAudit(), new FakeClock());
        var rotated = await refresh.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", issued.RefreshTokenRaw)), CancellationToken.None);

        Assert.That(
            async () => await refresh.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", issued.RefreshTokenRaw)), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());
        Assert.That(store.Items.All(t => t.RevokedAtUtc is not null), Is.True);
        Assert.That(rotated.RefreshTokenRaw, Is.Not.EqualTo(issued.RefreshTokenRaw));
    }

    [Test]
    [Category("Oficial")]
    public async Task RegistrarVenta_RejectedByVolume_DoesNotConsumeSequence()
    {
        var sequence = new FakeSequence();
        var sales = new FakeSales();
        var sut = CreateSale(sequence, sales);

        Assert.That(
            async () => await sut.ExecuteAsync(
                new RegistrarVentaCommand(ValidSale(1.5m, 1.0m, 0.9m, 4m, 80000m), Guid.NewGuid()),
                CancellationToken.None),
            Throws.TypeOf<BusinessRuleException>());

        Assert.That(sequence.Calls, Is.EqualTo(0));
        Assert.That(sales.Items, Is.Empty);
    }

    [Test]
    public async Task RegistrarVenta_Valid_PersistsAndPublishesWithoutWaiting()
    {
        var sequence = new FakeSequence();
        var sales = new FakeSales();
        var publisher = new FakePublisher();
        var sut = CreateSale(sequence, sales, publisher);

        var result = await sut.ExecuteAsync(
            new RegistrarVentaCommand(ValidSale(0.4m, 0.3m, 0.2m, 4m, 80000m) with { Total = 1m }, Guid.NewGuid()),
            CancellationToken.None);

        Assert.That(result.RemittanceNumber, Is.EqualTo(1000001));
        Assert.That(result.Liquidacion.Total, Is.EqualTo(54085.50m));
        Assert.That(publisher.Published, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Cotizar_DoesNotPersist()
    {
        var sut = new CotizarUseCase(new FakeParams(), new FakeCities(), new SettlementService(), new CotizacionRequestValidator());
        var result = await sut.ExecuteAsync(new CotizacionRequest
        {
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            Remitente = ValidParty(),
            Destinatario = ValidParty(),
            Paquete = new PaqueteDto { LargoM = 0.4m, AnchoM = 0.3m, AltoM = 0.2m, PesoKg = 4m, ValorDeclarado = 80000m }
        }, CancellationToken.None);

        Assert.That(result.Total, Is.EqualTo(54085.50m));
    }

    private static LoginUseCase CreateLogin(FakeUsers users, FakeRefreshStore store, FakeRefreshHasher? hasher = null) =>
        new(users, store, new FakePasswordHasher(), hasher ?? new FakeRefreshHasher(), new FakeJwt(), new FakeAudit(), new LoginRequestValidator(), new FakeClock());

    private static FakeUsers SeedUser()
    {
        var users = new FakeUsers();
        users.Items.Add(new Usuario
        {
            Id = Guid.NewGuid(),
            UserName = "operador",
            PasswordHash = "hash:Operador.2026!"
        });
        return users;
    }

    private static RegistrarVentaUseCase CreateSale(FakeSequence sequence, FakeSales sales, FakePublisher? publisher = null) =>
        new(new FakeParams(), new FakeCities(), sales, sequence, new FakeUow(), publisher ?? new FakePublisher(), new SettlementService(), new RegistrarVentaRequestValidator(), new FakeClock());

    private static RegistrarVentaRequest ValidSale(decimal l, decimal w, decimal h, decimal kg, decimal declared) => new()
    {
        OrigenCiudadCodigo = "11001",
        DestinoCiudadCodigo = "11001",
        Remitente = ValidParty(),
        Destinatario = ValidParty(),
        Paquete = new PaqueteDto { LargoM = l, AnchoM = w, AltoM = h, PesoKg = kg, ValorDeclarado = declared }
    };

    private static ParteDto ValidParty() => new()
    {
        TipoDocumento = "CC",
        NumeroDocumento = "1234567890",
        PrimerNombre = "Ana",
        PrimerApellido = "Pérez",
        Direccion = "Calle 1 # 2-3",
        Telefono = "3001234567"
    };
}
