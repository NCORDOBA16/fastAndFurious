using FastAndFurious.Api.Auth;
using FastAndFurious.Api.Configuration;
using FastAndFurious.Api.Middleware;
using FastAndFurious.Application;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.UseCases.Auth;
using FastAndFurious.Application.UseCases.Sales;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Persistence.Repositories;
using FastAndFurious.Infrastructure.Saga;
using FastAndFurious.Infrastructure.Seed;
using FastAndFurious.Tests;
using FastAndFurious.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FastAndFurious.Tests.Coverage;

[TestFixture]
public sealed class CoverageBranchTests
{
    [Test]
    public async Task StartupVerifier_FailureBranches_Throw()
    {
        await using var db = await SeededSqlOrInMemory();
        Assert.That(db.Database.IsSqlServer(), Is.True, "El verificador de arranque requiere SQL Server.");

        var previousUser = Environment.GetEnvironmentVariable("SEED_USERNAME");
        var previousPassword = Environment.GetEnvironmentVariable("SEED_PASSWORD");
        Environment.SetEnvironmentVariable("SEED_USERNAME", "usuario-inexistente");
        try
        {
            Assert.That(
                async () => await new StartupVerifier(db, new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher())
                    .VerifyAsync(CancellationToken.None),
                Throws.TypeOf<StartupVerificationException>().And.Message.Contains("usuario"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEED_USERNAME", previousUser);
        }

        Environment.SetEnvironmentVariable("SEED_PASSWORD", "clave-incorrecta");
        try
        {
            Assert.That(
                async () => await new StartupVerifier(db, new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher())
                    .VerifyAsync(CancellationToken.None),
                Throws.TypeOf<StartupVerificationException>().And.Message.Contains("hash"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SEED_PASSWORD", previousPassword);
        }
    }

    [Test]
    public async Task ExceptionHandler_MapsDomainAndContractFailures()
    {
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance, new FakeAudit(), TimeProvider.System);
        Assert.That(await Handle(handler, new ContractValidationException("contrato")), Is.EqualTo(400));
        Assert.That(await Handle(handler, new BusinessRuleException("tope", "VOLUME_LIMIT")), Is.EqualTo(422));
        Assert.That(await Handle(handler, new ResourceNotFoundException("no")), Is.EqualTo(404));
        Assert.That(await Handle(handler, new UnauthorizedException()), Is.EqualTo(401));
        Assert.That(await Handle(handler, new UserBlockedException()), Is.EqualTo(403));
        Assert.That(await Handle(handler, new BadHttpRequestException("json")), Is.EqualTo(400));
        Assert.That(await Handle(handler, new System.Text.Json.JsonException("json")), Is.EqualTo(400));
        Assert.That(await Handle(handler, new InvalidOperationException("boom")), Is.EqualTo(500));
    }

    [Test]
    public async Task RemainingUseCaseAndMapperBranches()
    {
        var cotizar = new CotizarUseCase(new FakeParams(), new FakeCities(), new SettlementService(), new CotizacionRequestValidator());
        Assert.That(
            async () => await cotizar.ExecuteAsync(new CotizacionRequest
            {
                OrigenCiudadCodigo = "11001",
                DestinoCiudadCodigo = "00000",
                Remitente = Party(),
                Destinatario = Party(),
                Paquete = new PaqueteDto { LargoM = 0.2m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 1m, ValorDeclarado = 10m }
            }, CancellationToken.None),
            Throws.TypeOf<ContractValidationException>());

        var users = new FakeUsers();
        var clock = new FakeClock();
        users.Items.Add(new Usuario
        {
            Id = Guid.NewGuid(),
            UserName = "operador",
            PasswordHash = "hash:x",
            IsBlocked = true,
            BlockedAtUtc = clock.UtcNow
        });
        var login = new LoginUseCase(users, new FakeRefreshStore(), new FakePasswordHasher(), new FakeRefreshHasher(), new FakeJwt(), new FakeAudit(), new LoginRequestValidator(), clock);
        Assert.That(
            async () => await login.ExecuteAsync(new LoginCommand(new LoginRequest { UserName = "operador", Password = "x" }, new AuthContext("1", null)), CancellationToken.None),
            Throws.TypeOf<UserBlockedException>());

        var store = new FakeRefreshStore();
        var hasher = new FakeRefreshHasher();
        var logout = new LogoutUseCase(store, hasher, new FakeAudit(), clock);
        var unknownLogout = await logout.ExecuteAsync(new LogoutCommand(Guid.NewGuid(), new AuthContext("1", "missing")), CancellationToken.None);
        Assert.That(unknownLogout, Is.True);

        store.Items.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = Guid.NewGuid(),
            TokenHash = hasher.Hash("orphan"),
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = clock.UtcNow.AddHours(1)
        });
        var refresh = new RefreshUseCase(store, users, hasher, new FakeJwt(), new FakeAudit(), clock);
        Assert.That(
            async () => await refresh.ExecuteAsync(new RefreshCommand(new AuthContext("1", "orphan")), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());

        var sales = new FakeSales();
        var venta = new Venta
        {
            Id = Guid.NewGuid(),
            RemittanceNumber = 9,
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            RemitenteJson = "null",
            DestinatarioJson = "{}",
            Liquidacion = null,
            SoldAtUtc = DateTime.UtcNow
        };
        sales.Items.Add(venta);
        Assert.That(
            async () => await new ObtenerVentaUseCase(sales).ExecuteAsync(venta.Id, CancellationToken.None),
            Throws.TypeOf<InvalidOperationException>());

        var withLiquidacion = new Venta
        {
            Id = Guid.NewGuid(),
            RemittanceNumber = 10,
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            RemitenteJson = """{"tipoDocumento":"CC","numeroDocumento":"1234567890","primerNombre":"Ana","primerApellido":"Perez","direccion":"Calle 1","telefono":"3001234567"}""",
            DestinatarioJson = """{"tipoDocumento":"CC","numeroDocumento":"1234567890","primerNombre":"Luis","primerApellido":"Gomez","direccion":"Calle 2","telefono":"3007654321"}""",
            Liquidacion = new Liquidacion { ValorBruto = 1, Total = 2 },
            SoldAtUtc = DateTime.UtcNow,
            PesoKg = 1,
            ValorDeclarado = 10
        };
        sales.Items.Add(withLiquidacion);
        var loaded = await new ObtenerVentaUseCase(sales).ExecuteAsync(withLiquidacion.Id, CancellationToken.None);
        Assert.That(loaded.OrigenCiudadNombre, Is.EqualTo("11001"));

        var uow = new FakeUow();
        var sequence = new FakeSequence();
        var publisher = new FakePublisher();
        var sale = new RegistrarVentaUseCase(new FakeParams(), new FakeCities(), new FakeSales(), sequence, uow, publisher, new SettlementService(), new RegistrarVentaRequestValidator(), clock);
        var created = await sale.ExecuteAsync(new RegistrarVentaCommand(new RegistrarVentaRequest
        {
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            Remitente = Party(),
            Destinatario = Party(),
            Paquete = new PaqueteDto { LargoM = 0.2m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 4m, ValorDeclarado = 80000m }
        }, Guid.NewGuid()), CancellationToken.None);
        Assert.That(created.RemittanceNumber, Is.EqualTo(1000001));
    }

    [Test]
    public void RemainingValidationCookieEnvironmentAndSettlementBranches()
    {
        var party = new ParteDtoValidator();
        Assert.That(party.Validate(Party() with { PrimerNombre = "" }).IsValid, Is.False);
        Assert.That(party.Validate(Party() with { NumeroDocumento = "" }).IsValid, Is.False);
        Assert.That(party.Validate(Party() with { TipoDocumento = "CE", NumeroDocumento = "!!!" }).IsValid, Is.False);

        Assert.That(
            () => new SettlementService().Settle(
                new SettlementRequest { LengthM = 0.2m, WidthM = 0.2m, HeightM = 0.2m, WeightKg = 1m, DeclaredValue = 0m },
                FakeParamsDefaults()),
            Throws.TypeOf<ContractValidationException>());
        Assert.That(new ContractValidationException("x", ["a", "b"]).Errors, Has.Count.EqualTo(2));
        Assert.That(ApiResponse<int>.Fail(400, "x", ["e"]).Errors, Does.Contain("e"));

        Environment.SetEnvironmentVariable("COOKIE_SAMESITE", "Lax");
        Environment.SetEnvironmentVariable("COOKIE_SECURE", "true");
        RefreshCookie.Append(new DefaultHttpContext().Response, "tok", DateTime.UtcNow.AddMinutes(5));
        Environment.SetEnvironmentVariable("COOKIE_SECURE", "false");

        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        TestEncryptedConnection.ApplyToEnvironment();
        Assert.That(RequiredEnvironment.ConnectionString(), Does.Contain("FastAndFurious"));
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);

        var previousSaga = Environment.GetEnvironmentVariable("SAGA_DATA_PATH");
        Environment.SetEnvironmentVariable("SAGA_DATA_PATH", "saga-rel");
        _ = new FileSagaStore();
        Environment.SetEnvironmentVariable("SAGA_DATA_PATH", previousSaga);

        var previousFactoryCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousFactoryKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        TestEncryptedConnection.ApplyToEnvironment();
        using var designed = new FastAndFuriousDbContextFactory().CreateDbContext([]);
        Assert.That(designed, Is.Not.Null);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousFactoryCipher);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousFactoryKey);
    }

    [Test]
    public async Task ParametrosRepository_MissingKey_Throws_AndSagaPdfFailureGoesToDlq()
    {
        await using var db = CreateInMemory();
        var repo = new ParametrosRepository(db);
        Assert.That(
            async () => await repo.GetTariffParametersAsync(CancellationToken.None),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("parámetro"));

        var previous = Environment.GetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE");
        Environment.SetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE", SagaStages.Pdf);
        Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "1");
        try
        {
            var root = Path.Combine(Path.GetTempPath(), "faf-saga-pdf-" + Guid.NewGuid().ToString("N"));
            var store = new FileSagaStore(root);
            var processor = new LocalSagaProcessor(store, NullLogger<LocalSagaProcessor>.Instance);
            await processor.ProcessAsync(new SagaWorkItem { VentaId = Guid.NewGuid(), Remesa = 77, SoldAtUtc = DateTime.UtcNow }, CancellationToken.None);
            Assert.That(await store.HasCompletedAsync(77, SagaStages.Dian, CancellationToken.None), Is.False);
            Assert.That(Directory.Exists(Path.Combine(root, "dlq")), Is.True);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE", previous);
            Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "3");
        }
    }

    private static async Task<int> Handle(ApiExceptionHandler handler, Exception exception)
    {
        var http = new DefaultHttpContext();
        http.Response.Body = new MemoryStream();
        var handled = await handler.TryHandleAsync(http, exception, CancellationToken.None);
        Assert.That(handled, Is.True);
        return http.Response.StatusCode;
    }

    private static FastAndFuriousDbContext CreateInMemory()
    {
        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FastAndFuriousDbContext(options);
    }

    private static async Task<FastAndFuriousDbContext> SeededSqlOrInMemory()
    {
        try
        {
            var connection = TestEncryptedConnection.Plaintext;
            await using var probe = new Microsoft.Data.SqlClient.SqlConnection(connection);
            await probe.OpenAsync();
            var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>().UseSqlServer(connection).Options;
            var db = new FastAndFuriousDbContext(options);
            await db.Database.MigrateAsync();
            await new DataSeeder(db, new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher(), TimeProvider.System)
                .SeedAsync(CancellationToken.None);
            return db;
        }
        catch
        {
            return CreateInMemory();
        }
    }

    private static ParteDto Party() => new()
    {
        TipoDocumento = "CC",
        NumeroDocumento = "1234567890",
        PrimerNombre = "Ana",
        PrimerApellido = "Perez",
        Direccion = "Calle 1 # 2-3",
        Telefono = "3001234567"
    };

    private static TariffParameters FakeParamsDefaults() => new()
    {
        TarifaBase = 45000m,
        PesoBaseKg = 5m,
        ValorKgAdicional = 2000m,
        TopeValorDeclarado = 1500000m,
        TopeVolumenM3 = 1.2m,
        IvaTasa = 0.19m,
        Ranges = [new DeclaredValueRange { MinExclusive = 0m, MaxInclusive = 1500000m, Rate = 0.01m }]
    };
}
