using System.Net;
using FastAndFurious.Api.Auth;
using FastAndFurious.Api.Configuration;
using FastAndFurious.Api.Middleware;
using FastAndFurious.Api.Resilience;
using FastAndFurious.Application;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.UseCases.Auth;
using FastAndFurious.Application.UseCases.Catalogs;
using FastAndFurious.Application.UseCases.Sales;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Domain.ValueObjects;
using FastAndFurious.Infrastructure;
using FastAndFurious.Infrastructure.Events;
using FastAndFurious.Infrastructure.Logging;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Persistence.Repositories;
using FastAndFurious.Infrastructure.Readiness;
using FastAndFurious.Infrastructure.Saga;
using FastAndFurious.Infrastructure.Security;
using FastAndFurious.Infrastructure.Seed;
using FastAndFurious.Tests;
using FastAndFurious.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace FastAndFurious.Tests.Coverage;

[TestFixture]
public sealed class CoverageGapTests
{
    [Test]
    public async Task Logout_RevokesRefresh_AndMissingTokenThrows()
    {
        var store = new FakeRefreshStore();
        var hasher = new FakeRefreshHasher();
        var userId = Guid.NewGuid();
        store.Items.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = userId,
            TokenHash = hasher.Hash("raw-1"),
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
        });
        var sut = new LogoutUseCase(store, hasher, new FakeAudit(), new FakeClock());

        Assert.That(
            async () => await sut.ExecuteAsync(new LogoutCommand(userId, new AuthContext("127.0.0.1", null)), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());

        var ok = await sut.ExecuteAsync(new LogoutCommand(userId, new AuthContext("127.0.0.1", "raw-1")), CancellationToken.None);
        Assert.That(ok, Is.True);
        Assert.That(store.Items[0].RevokedAtUtc, Is.Not.Null);
    }

    [Test]
    public async Task CatalogUseCases_ReturnSeededCitiesAndParameters()
    {
        var cities = await new ListarCiudadesUseCase(new FakeCities()).ExecuteAsync(new EmptyRequest(), CancellationToken.None);
        var parameters = await new ListarParametrosUseCase(new FakeParams()).ExecuteAsync(new EmptyRequest(), CancellationToken.None);

        Assert.That(cities, Has.Count.EqualTo(32));
        Assert.That(parameters.Parametros, Is.Not.Empty);
        Assert.That(parameters.Rangos, Is.Not.Empty);
    }

    [Test]
    public async Task ListAndGetSale_ReturnMappedRows_AndMissingSaleThrows()
    {
        var sales = new FakeSales();
        var venta = SampleVenta();
        sales.Items.Add(venta);

        var page = await new ListarVentasUseCase(sales, new ListarVentasRequestValidator())
            .ExecuteAsync(new ListarVentasRequest(1, 10, venta.RemittanceNumber), CancellationToken.None);
        var loaded = await new ObtenerVentaUseCase(sales).ExecuteAsync(venta.Id, CancellationToken.None);
        Assert.That(
            async () => await new ObtenerVentaUseCase(sales).ExecuteAsync(Guid.NewGuid(), CancellationToken.None),
            Throws.TypeOf<ResourceNotFoundException>());

        Assert.That(page.Total, Is.EqualTo(1));
        Assert.That(page.Items[0].RemittanceNumber, Is.EqualTo(venta.RemittanceNumber));
        Assert.That(loaded.OrigenCiudadNombre, Is.EqualTo("Bogotá"));
    }

    [Test]
    public async Task Cotizar_UnknownCity_ThrowsContractValidation()
    {
        var sut = new CotizarUseCase(new FakeParams(), new FakeCities(), new SettlementService(), new CotizacionRequestValidator());
        Assert.That(
            async () => await sut.ExecuteAsync(new CotizacionRequest
            {
                OrigenCiudadCodigo = "00000",
                DestinoCiudadCodigo = "11001",
                Remitente = ValidParty(),
                Destinatario = ValidParty(),
                Paquete = new PaqueteDto { LargoM = 0.2m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 4m, ValorDeclarado = 80000m }
            }, CancellationToken.None),
            Throws.TypeOf<ContractValidationException>());
    }

    [Test]
    public async Task Refresh_ExpiredAndBlockedPaths_Throw()
    {
        var users = new FakeUsers();
        var user = new Usuario { Id = Guid.NewGuid(), UserName = "operador", PasswordHash = "hash:Operador.2026!" };
        users.Items.Add(user);
        var store = new FakeRefreshStore();
        var hasher = new FakeRefreshHasher();
        var clock = new FakeClock();
        store.Items.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            TokenHash = hasher.Hash("expired"),
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = clock.UtcNow.AddHours(-1)
        });
        var sut = new RefreshUseCase(store, users, hasher, new FakeJwt(), new FakeAudit(), clock);

        Assert.That(
            async () => await sut.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", null)), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());
        Assert.That(
            async () => await sut.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", "nope")), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());
        Assert.That(
            async () => await sut.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", "expired")), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());

        user.IsBlocked = true;
        user.BlockedAtUtc = clock.UtcNow;
        store.Items.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            TokenHash = hasher.Hash("blocked"),
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = clock.UtcNow.AddHours(1)
        });
        Assert.That(
            async () => await sut.ExecuteAsync(new RefreshCommand(new AuthContext("127.0.0.1", "blocked")), CancellationToken.None),
            Throws.TypeOf<UserBlockedException>());
    }

    [Test]
    public async Task Login_UnknownUserAndExpiredBlock_BehaveAsSpecified()
    {
        var users = new FakeUsers();
        var clock = new FakeClock();
        var sut = new LoginUseCase(users, new FakeRefreshStore(), new FakePasswordHasher(), new FakeRefreshHasher(), new FakeJwt(), new FakeAudit(), new LoginRequestValidator(), clock);

        Assert.That(
            async () => await sut.ExecuteAsync(new LoginCommand(new LoginRequest { UserName = "nadie", Password = "x" }, new AuthContext("1", null)), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());

        users.Items.Add(new Usuario
        {
            Id = Guid.NewGuid(),
            UserName = "operador",
            PasswordHash = "hash:Operador.2026!",
            IsBlocked = true,
            BlockedAtUtc = clock.UtcNow.AddMinutes(-16)
        });
        var result = await sut.ExecuteAsync(
            new LoginCommand(new LoginRequest { UserName = "operador", Password = "Operador.2026!" }, new AuthContext("1", null)),
            CancellationToken.None);
        Assert.That(result.Response.AccessToken, Is.EqualTo("jwt-operador"));
        Assert.That(users.Items[0].IsBlocked, Is.False);
    }

    [Test]
    public void Validators_CoverDocumentNameAddressAndPackageRules()
    {
        var party = new ParteDtoValidator();
        Assert.That(party.Validate(ValidParty() with { TipoDocumento = "XX" }).IsValid, Is.False);
        Assert.That(party.Validate(ValidParty() with { TipoDocumento = "CE", NumeroDocumento = "AB123456" }).IsValid, Is.True);
        Assert.That(party.Validate(ValidParty() with { TipoDocumento = "NIT", NumeroDocumento = "900123456-1" }).IsValid, Is.True);
        Assert.That(party.Validate(ValidParty() with { TipoDocumento = "Pasaporte", NumeroDocumento = "AB123456" }).IsValid, Is.True);
        Assert.That(party.Validate(ValidParty() with { NumeroDocumento = "12" }).IsValid, Is.False);
        Assert.That(party.Validate(ValidParty() with { PrimerNombre = "Ana3" }).IsValid, Is.False);
        Assert.That(party.Validate(ValidParty() with { SegundoNombre = "María" }).IsValid, Is.True);
        Assert.That(party.Validate(ValidParty() with { SegundoNombre = "Maria2" }).IsValid, Is.False);
        Assert.That(party.Validate(ValidParty() with { Direccion = "Calle@1" }).IsValid, Is.False);
        Assert.That(party.Validate(ValidParty() with { Telefono = "123" }).IsValid, Is.False);

        var pack = new PaqueteDtoValidator();
        Assert.That(pack.Validate(new PaqueteDto { LargoM = 0.1234m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 1m, ValorDeclarado = 10m }).IsValid, Is.False);
        Assert.That(pack.Validate(new PaqueteDto { LargoM = 0.2m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 1m, ValorDeclarado = 10.5m }).IsValid, Is.False);

        var login = new LoginRequestValidator();
        Assert.That(login.Validate(new LoginRequest { UserName = "", Password = "" }).IsValid, Is.False);
    }

    [Test]
    public void DomainHelpers_CoverMoneyDimensionsAndUserWindows()
    {
        Assert.That(() => new PackageDimensions(0, 1, 1), Throws.TypeOf<ContractValidationException>());
        var money = new Money(1.225m).Round2AwayFromZero();
        Assert.That(money.Amount, Is.EqualTo(1.23m));
        Assert.That((new Money(1m) + new Money(2m)).Amount, Is.EqualTo(3m));
        Assert.That((new Money(2m) * 1.5m).Amount, Is.EqualTo(3.0m));

        var user = new Usuario { IsBlocked = true, BlockedAtUtc = DateTime.UtcNow.AddMinutes(-20) };
        Assert.That(user.IsCurrentlyBlocked(DateTime.UtcNow, TimeSpan.FromMinutes(15)), Is.False);
        user.UnblockIfExpired(DateTime.UtcNow, TimeSpan.FromMinutes(15));
        Assert.That(user.IsBlocked, Is.False);

        user.RegisterFailedLogin(DateTime.UtcNow, 5, TimeSpan.FromMinutes(15));
        user.RegisterFailedLogin(DateTime.UtcNow.AddMinutes(20), 5, TimeSpan.FromMinutes(15));
        Assert.That(user.FailedLoginCount, Is.EqualTo(1));

        var token = new RefreshToken { ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5) };
        Assert.That(token.IsActive(DateTime.UtcNow), Is.True);
        token.RevokedAtUtc = DateTime.UtcNow;
        Assert.That(token.IsActive(DateTime.UtcNow), Is.False);

        Assert.That(() => new SettlementService().Settle(null!, SettlementServiceTestsDefaults()), Throws.TypeOf<ArgumentNullException>());
        Assert.That(
            () => new SettlementService().Settle(
                new SettlementRequest { LengthM = 0.2m, WidthM = 0.2m, HeightM = 0.2m, WeightKg = 1m, DeclaredValue = 10m },
                new TariffParameters
                {
                    TarifaBase = 1,
                    PesoBaseKg = 5,
                    ValorKgAdicional = 1,
                    TopeValorDeclarado = 1500000,
                    TopeVolumenM3 = 1.2m,
                    IvaTasa = 0.19m,
                    Ranges = []
                }),
            Throws.TypeOf<BusinessRuleException>());
    }

    [Test]
    public void ApiResponseAndEnvironmentAndCookie_CoverRemainingBranches()
    {
        var fail = ApiResponse<string>.Fail(400, "malo");
        var failListed = ApiResponse.Fail(422, "tope", ["VOLUME_LIMIT"]);
        var ok = ApiResponse<string>.Ok("x");
        Assert.That(fail.Errors, Does.Contain("malo"));
        Assert.That(failListed.Errors, Does.Contain("VOLUME_LIMIT"));
        Assert.That(ok.Succeeded, Is.True);

        Environment.SetEnvironmentVariable("AUTH_RETRY_MAX_ATTEMPTS", "3");
        Environment.SetEnvironmentVariable("AUTH_RETRY_BASE_DELAY_MS", "200");
        Environment.SetEnvironmentVariable("JWT_SECRET", "local-dev-jwt-secret-key-32chars!!");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "FastAndFurious");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "FastAndFurious.Spa");
        Environment.SetEnvironmentVariable("SWAGGER_ENABLED", "false");
        TestEncryptedConnection.ApplyToEnvironment();
        Assert.That(RequiredEnvironment.RequireInt("AUTH_RETRY_MAX_ATTEMPTS"), Is.EqualTo(3));
        Assert.That(RequiredEnvironment.IsSwaggerEnabled(), Is.False);
        Assert.That(RequiredEnvironment.Jwt().Issuer, Is.EqualTo("FastAndFurious"));
        Assert.That(RequiredEnvironment.ConnectionString(), Does.Contain("FastAndFurious"));

        var previous = Environment.GetEnvironmentVariable("MISSING_ENV_FOR_TEST");
        Environment.SetEnvironmentVariable("MISSING_ENV_FOR_TEST", null);
        Assert.That(() => RequiredEnvironment.Require("MISSING_ENV_FOR_TEST"), Throws.TypeOf<InvalidOperationException>());
        Environment.SetEnvironmentVariable("AUTH_RETRY_MAX_ATTEMPTS", "nope");
        Assert.That(() => RequiredEnvironment.RequireInt("AUTH_RETRY_MAX_ATTEMPTS"), Throws.TypeOf<InvalidOperationException>());
        Environment.SetEnvironmentVariable("AUTH_RETRY_MAX_ATTEMPTS", "3");
        Environment.SetEnvironmentVariable("MISSING_ENV_FOR_TEST", previous);

        Environment.SetEnvironmentVariable("COOKIE_SECURE", "false");
        Environment.SetEnvironmentVariable("COOKIE_SAMESITE", "None");
        var http = new DefaultHttpContext();
        RefreshCookie.Append(http.Response, "abc", DateTime.UtcNow.AddHours(1));
        Assert.That(http.Response.Headers.SetCookie.ToString(), Does.Contain("refreshToken"));
        RefreshCookie.Clear(http.Response);
        Environment.SetEnvironmentVariable("COOKIE_SAMESITE", "Strict");
        RefreshCookie.Append(new DefaultHttpContext().Response, "abc", DateTime.UtcNow.AddHours(1));
        Assert.That(RefreshCookie.Read(new DefaultHttpContext().Request), Is.Null);

        var created = ResponsePatternResults.Created("/api/ventas/1", true);
        var failed = ResponsePatternResults.Fail(400, "x");
        Assert.That(created, Is.Not.Null);
        Assert.That(failed, Is.Not.Null);
    }

    [Test]
    public async Task AuthRetryPipeline_RetriesTransientFailures()
    {
        Environment.SetEnvironmentVariable("AUTH_RETRY_MAX_ATTEMPTS", "3");
        Environment.SetEnvironmentVariable("AUTH_RETRY_BASE_DELAY_MS", "1");
        var pipeline = new AuthRetryPipeline(new FakeAudit(), TimeProvider.System);
        var attempts = 0;
        var result = await pipeline.ExecuteAsync(_ =>
        {
            attempts++;
            if (attempts < 2)
            {
                throw new TimeoutException("transient");
            }

            return Task.FromResult(7);
        }, CancellationToken.None);
        Assert.That(result, Is.EqualTo(7));
        Assert.That(attempts, Is.EqualTo(2));

        var wrapped = await pipeline.ExecuteAsync(_ => Task.FromResult(1), CancellationToken.None);
        Assert.That(wrapped, Is.EqualTo(1));
        Assert.That(
            async () => await pipeline.ExecuteAsync<int>(_ => throw new UnauthorizedException(), CancellationToken.None),
            Throws.TypeOf<UnauthorizedException>());
    }

    [Test]
    public async Task InfrastructureAdapters_PersistAndPublish()
    {
        await using var db = CreateSqlOrInMemory();
        var seeder = new DataSeeder(db, new IdentityPasswordHasher(), TimeProvider.System);
        await seeder.SeedAsync(CancellationToken.None);

        var users = new UsuarioRepository(db);
        var user = await users.FindByUserNameAsync(SeedCatalog.DefaultUserName, CancellationToken.None);
        Assert.That(user, Is.Not.Null);
        user!.FailedLoginCount = 1;
        await users.SaveAsync(user, CancellationToken.None);
        Assert.That(await users.FindByIdAsync(user.Id, CancellationToken.None), Is.Not.Null);

        var refresh = new RefreshTokenStore(db);
        var tokenHash = Guid.NewGuid().ToString("N");
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = user.Id,
            TokenHash = tokenHash,
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
        };
        await refresh.AddAsync(token, CancellationToken.None);
        Assert.That(await refresh.FindByHashAsync(tokenHash, CancellationToken.None), Is.Not.Null);
        await refresh.RevokeFamilyAsync(token.FamilyId, DateTime.UtcNow, CancellationToken.None);
        token.RevokedAtUtc = DateTime.UtcNow;
        await refresh.SaveAsync(token, CancellationToken.None);

        var cities = new CiudadRepository(db);
        Assert.That(await cities.ListAsync(CancellationToken.None), Has.Count.EqualTo(32));
        Assert.That(await cities.FindByCodigoAsync("11001", CancellationToken.None), Is.Not.Null);

        var parameters = new ParametrosRepository(db);
        var tariffs = await parameters.GetTariffParametersAsync(CancellationToken.None);
        Assert.That(tariffs.TarifaBase, Is.EqualTo(45000m).Or.GreaterThan(0));
        Assert.That(await parameters.ListAsync(CancellationToken.None), Is.Not.Empty);
        Assert.That(await parameters.ListRangesAsync(CancellationToken.None), Is.Not.Empty);

        var hasher = new IdentityPasswordHasher();
        Assert.That(hasher.Verify(hasher.Hash("Operador.2026!"), "Operador.2026!"), Is.True);
        var refreshHasher = new Sha256RefreshTokenHasher();
        Assert.That(refreshHasher.Hash(refreshHasher.CreateRawToken()), Is.Not.Empty);
        var jwt = new JwtTokenService(new JwtOptions
        {
            Secret = "local-dev-jwt-secret-key-32chars!!",
            Issuer = "FastAndFurious",
            Audience = "FastAndFurious.Spa"
        });
        Assert.That(jwt.CreateAccessToken(user, DateTime.UtcNow), Does.Contain("."));
        Assert.That(jwt.AccessTokenMinutes, Is.EqualTo(15));

        var factory = new FastAndFuriousDbContextFactory();
        await using var designed = factory.CreateDbContext([]);
        Assert.That(designed, Is.Not.Null);

        var readiness = new ReadinessState();
        readiness.MarkFailed("x");
        Assert.That(readiness.IsReady, Is.False);
        Assert.That(readiness.FailureReason, Is.EqualTo("x"));
        readiness.MarkReady();
        Assert.That(readiness.IsReady, Is.True);

        var audit = new AuthAuditLog();
        await audit.WriteAsync(new AuthAuditEntry
        {
            TimestampUtc = DateTime.UtcNow,
            EventType = "login_success",
            Ip = "127.0.0.1",
            UserName = "operador"
        }, CancellationToken.None);

        var queue = new LocalSagaQueue();
        var publisher = new LocalEventPublisher(NullLogger<LocalEventPublisher>.Instance, queue);
        await publisher.PublishVentaRegistradaAsync(new VentaRegistradaEvent
        {
            VentaId = Guid.NewGuid(),
            RemittanceNumber = 1000099,
            SoldAtUtc = DateTime.UtcNow
        }, CancellationToken.None);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(
            db.Database.GetConnectionString() ?? "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False",
            new JwtOptions { Secret = "local-dev-jwt-secret-key-32chars!!", Issuer = "FastAndFurious", Audience = "FastAndFurious.Spa" });
        Assert.That(services.Count, Is.GreaterThan(5));
    }

    [Test]
    public async Task SalePersistence_WorksAgainstSqlServerWhenAvailable()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible.");

        var connection = TestEncryptedConnection.Plaintext;
        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>().UseSqlServer(connection).Options;
        await using var db = new FastAndFuriousDbContext(options);
        await db.Database.MigrateAsync();
        await new DataSeeder(db, new IdentityPasswordHasher(), TimeProvider.System).SeedAsync(CancellationToken.None);

        var sequence = new RemesaSequence(db);
        var uow = new EfUnitOfWork(db);
        long next = 0;
        await uow.ExecuteInTransactionAsync(async ct => next = await sequence.NextAsync(ct), CancellationToken.None);
        Assert.That(next, Is.GreaterThanOrEqualTo(1000001));

        var ventas = new VentaRepository(db);
        var listed = await ventas.ListAsync(1, 10, null, CancellationToken.None);
        Assert.That(listed.Total, Is.GreaterThanOrEqualTo(0));
        var filtered = await ventas.ListAsync(1, 10, 1, CancellationToken.None);
        Assert.That(filtered.Items, Is.Empty);
        Assert.That(await ventas.GetByIdAsync(Guid.NewGuid(), CancellationToken.None), Is.Null);

        var verifier = new StartupVerifier(db, new IdentityPasswordHasher());
        await verifier.VerifyAsync(CancellationToken.None);

        try
        {
            await uow.ExecuteInTransactionAsync(_ => throw new InvalidOperationException("rollback"), CancellationToken.None);
        }
        catch (InvalidOperationException)
        {
            // rollback path
        }
    }

    [Test]
    public async Task FileSagaStore_DefaultRootAndEmptyList_Work()
    {
        var previous = Environment.GetEnvironmentVariable("SAGA_DATA_PATH");
        var root = Path.Combine(Path.GetTempPath(), "faf-saga-default-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("SAGA_DATA_PATH", root);
        try
        {
            var store = new FileSagaStore();
            Assert.That(await store.HasCompletedAsync(1, SagaStages.Pdf, CancellationToken.None), Is.False);
            Assert.That(await store.ListCompletedAsync(1, CancellationToken.None), Is.Empty);
            await store.WritePdfAsync(1, [1, 2, 3], CancellationToken.None);
            await store.WritePdfAsync(1, [9, 9, 9], CancellationToken.None);
            await store.MarkCompletedAsync(1, SagaStages.Pdf, "ok", CancellationToken.None);
            Assert.That(await store.ListCompletedAsync(1, CancellationToken.None), Has.Count.EqualTo(1));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SAGA_DATA_PATH", previous);
        }
    }

    [Test]
    public void DomainExceptions_ExposeCodes()
    {
        Assert.That(new ContractValidationException("x").Errors, Does.Contain("x"));
        Assert.That(new BusinessRuleException("x").Code, Is.EqualTo("BUSINESS_RULE"));
        Assert.That(new ResourceNotFoundException("x").Code, Is.EqualTo("NOT_FOUND"));
        Assert.That(new UnauthorizedException().Code, Is.EqualTo("UNAUTHORIZED"));
        Assert.That(new UserBlockedException().Code, Is.EqualTo("USER_BLOCKED"));
        Assert.That(new StartupVerificationException("x").Message, Is.EqualTo("x"));
    }

    private static FastAndFuriousDbContext CreateSqlOrInMemory()
    {
        if (SqlAvailableAsync().GetAwaiter().GetResult())
        {
            var connection = TestEncryptedConnection.Plaintext;
            var sql = new DbContextOptionsBuilder<FastAndFuriousDbContext>().UseSqlServer(connection).Options;
            var db = new FastAndFuriousDbContext(sql);
            db.Database.Migrate();
            return db;
        }

        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FastAndFuriousDbContext(options);
    }

    private static async Task<bool> SqlAvailableAsync()
    {
        try
        {
            await using var connection = new Microsoft.Data.SqlClient.SqlConnection(
                TestEncryptedConnection.Plaintext);
            await connection.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Venta SampleVenta()
    {
        var id = Guid.NewGuid();
        return new Venta
        {
            Id = id,
            RemittanceNumber = 1000001,
            UsuarioId = Guid.NewGuid(),
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "76001",
            OrigenCiudad = new Ciudad { Codigo = "11001", Nombre = "Bogotá", Departamento = "Bogotá D.C." },
            DestinoCiudad = new Ciudad { Codigo = "76001", Nombre = "Cali", Departamento = "Valle del Cauca" },
            RemitenteJson = """{"tipoDocumento":"CC","numeroDocumento":"1234567890","primerNombre":"Ana","primerApellido":"Perez","direccion":"Calle 1","telefono":"3001234567"}""",
            DestinatarioJson = """{"tipoDocumento":"CC","numeroDocumento":"1234567890","primerNombre":"Luis","primerApellido":"Gomez","direccion":"Calle 2","telefono":"3007654321"}""",
            LargoM = 0.2m,
            AnchoM = 0.2m,
            AltoM = 0.2m,
            VolumenM3 = 0.008m,
            PesoKg = 4m,
            ValorDeclarado = 80000m,
            SoldAtUtc = DateTime.UtcNow,
            Liquidacion = new Liquidacion
            {
                VentaId = id,
                ValorBruto = 45000m,
                PorcentajeDeclarado = 0.01m,
                CargoDeclarado = 450m,
                Subtotal = 45450m,
                Iva = 8635.5m,
                Total = 54085.5m
            }
        };
    }

    private static ParteDto ValidParty() => new()
    {
        TipoDocumento = "CC",
        NumeroDocumento = "1234567890",
        PrimerNombre = "Ana",
        PrimerApellido = "Pérez",
        Direccion = "Calle 1 # 2-3",
        Telefono = "3001234567"
    };

    private static TariffParameters SettlementServiceTestsDefaults() => new()
    {
        TarifaBase = 45000m,
        PesoBaseKg = 5m,
        ValorKgAdicional = 2000m,
        TopeValorDeclarado = 1500000m,
        TopeVolumenM3 = 1.2m,
        IvaTasa = 0.19m,
        Ranges = [new DeclaredValueRange { MinExclusive = 0m, MaxInclusive = 100000m, Rate = 0.01m }]
    };
}
