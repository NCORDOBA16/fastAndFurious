using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using FastAndFurious.Api.Auth;
using FastAndFurious.Api.Configuration;
using FastAndFurious.Api.Resilience;
using FastAndFurious.Application;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Application.UseCases.Auth;
using FastAndFurious.Application.UseCases.Sales;
using FastAndFurious.Application.Validation;
using FastAndFurious.Domain.Entities;
using FastAndFurious.Domain.Exceptions;
using FastAndFurious.Domain.Settlement;
using FastAndFurious.Infrastructure;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Persistence.Repositories;
using FastAndFurious.Infrastructure.Readiness;
using FastAndFurious.Infrastructure.Saga;
using FastAndFurious.Infrastructure.Seed;
using FastAndFurious.Tests;
using FastAndFurious.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.IdentityModel.Tokens;

namespace FastAndFurious.Tests.Coverage;

[TestFixture]
[NonParallelizable]
public sealed class CoverageRemainingBranchTests
{
    [Test]
    public async Task MapperAndSaleFallbackBranches_AreExercised()
    {
        var validParty = """{"tipoDocumento":"CC","numeroDocumento":"1234567890","primerNombre":"Ana","primerApellido":"Perez","direccion":"Calle 1","telefono":"3001234567"}""";
        var sales = new FakeSales();
        sales.Items.Add(new Venta
        {
            Id = Guid.NewGuid(),
            RemittanceNumber = 42,
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            RemitenteJson = "null",
            DestinatarioJson = "null",
            Liquidacion = null,
            SoldAtUtc = DateTime.UtcNow,
            PesoKg = 1,
            ValorDeclarado = 10
        });
        var page = await new ListarVentasUseCase(sales, new ListarVentasRequestValidator())
            .ExecuteAsync(new ListarVentasRequest(1, 10, null), CancellationToken.None);
        Assert.That(page.Items[0].OrigenCiudadNombre, Is.EqualTo("11001"));
        Assert.That(page.Items[0].OrigenDireccion, Is.EqualTo(string.Empty));
        Assert.That(page.Items[0].Total, Is.EqualTo(0));

        var missingDest = new Venta
        {
            Id = Guid.NewGuid(),
            RemittanceNumber = 43,
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            RemitenteJson = validParty,
            DestinatarioJson = "null",
            Liquidacion = new Liquidacion { Total = 1 },
            SoldAtUtc = DateTime.UtcNow
        };
        sales.Items.Add(missingDest);
        Assert.That(
            async () => await new ObtenerVentaUseCase(sales).ExecuteAsync(missingDest.Id, CancellationToken.None),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("Destinatario"));

        var missingLiq = new Venta
        {
            Id = Guid.NewGuid(),
            RemittanceNumber = 44,
            OrigenCiudadCodigo = "11001",
            DestinoCiudadCodigo = "05001",
            RemitenteJson = validParty,
            DestinatarioJson = validParty,
            Liquidacion = null,
            SoldAtUtc = DateTime.UtcNow
        };
        sales.Items.Add(missingLiq);
        Assert.That(
            async () => await new ObtenerVentaUseCase(sales).ExecuteAsync(missingLiq.Id, CancellationToken.None),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("Liquidación"));

        var dropping = new DroppingSales();
        var sale = new RegistrarVentaUseCase(
            new FakeParams(),
            new FakeCities(),
            dropping,
            new FakeSequence(),
            new FakeUow(),
            new FakePublisher(),
            new SettlementService(),
            new RegistrarVentaRequestValidator(),
            new FakeClock());
        var created = await sale.ExecuteAsync(new RegistrarVentaCommand(ValidSale(), Guid.NewGuid()), CancellationToken.None);
        Assert.That(created.RemittanceNumber, Is.EqualTo(1000001));

        var noPersist = new RegistrarVentaUseCase(
            new FakeParams(),
            new FakeCities(),
            new FakeSales(),
            new FakeSequence(),
            new NoOpUow(),
            new FakePublisher(),
            new SettlementService(),
            new RegistrarVentaRequestValidator(),
            new FakeClock());
        Assert.That(
            async () => await noPersist.ExecuteAsync(new RegistrarVentaCommand(ValidSale(), Guid.NewGuid()), CancellationToken.None),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("persistió"));

        await new LoginRequestValidator().EnsureValidAsync(
            new LoginRequest { UserName = "operador", Password = "x" },
            CancellationToken.None);
    }

    [Test]
    public void EnvironmentCookieFactoryAndSagaAttemptBranches()
    {
        var previousSecure = Environment.GetEnvironmentVariable("COOKIE_SECURE");
        Environment.SetEnvironmentVariable("COOKIE_SECURE", null);
        RefreshCookie.Append(new DefaultHttpContext().Response, "tok", DateTime.UtcNow.AddMinutes(1));
        Environment.SetEnvironmentVariable("COOKIE_SECURE", previousSecure);

        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = "refreshToken=abc";
        Assert.That(RefreshCookie.Read(http.Request), Is.EqualTo("abc"));

        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", null);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", null);
        Assert.That(() => RequiredEnvironment.ConnectionString(), Throws.TypeOf<InvalidOperationException>());
        Assert.That(() => new FastAndFuriousDbContextFactory().CreateDbContext([]), Throws.TypeOf<InvalidOperationException>());
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);

        var previousAttempts = Environment.GetEnvironmentVariable("SAGA_MAX_ATTEMPTS");
        Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "0");
        _ = new LocalSagaProcessor(new FileSagaStore(Path.Combine(Path.GetTempPath(), "faf-saga-attempts")), NullLogger<LocalSagaProcessor>.Instance);
        Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", "nope");
        _ = new LocalSagaProcessor(new FileSagaStore(Path.Combine(Path.GetTempPath(), "faf-saga-attempts-2")), NullLogger<LocalSagaProcessor>.Instance);
        Environment.SetEnvironmentVariable("SAGA_MAX_ATTEMPTS", previousAttempts);
    }

    [Test]
    public async Task AuthRetry_InnerTransient_AndSagaWorkerPaths()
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
                throw new InvalidOperationException("wrap", new TimeoutException("inner"));
            }

            return Task.FromResult(9);
        }, CancellationToken.None);
        Assert.That(result, Is.EqualTo(9));

        var root = Path.Combine(Path.GetTempPath(), "faf-saga-worker-" + Guid.NewGuid().ToString("N"));
        var queue = new LocalSagaQueue();
        var processor = new LocalSagaProcessor(new FileSagaStore(root), NullLogger<LocalSagaProcessor>.Instance);
        var worker = new LocalSagaWorker(queue, processor, NullLogger<LocalSagaWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        await queue.EnqueueAsync(new SagaWorkItem { VentaId = Guid.NewGuid(), Remesa = 88, SoldAtUtc = DateTime.UtcNow }, CancellationToken.None);
        await WaitForPdfAsync(root, 88);
        await worker.StopAsync(CancellationToken.None);
        Assert.That(File.Exists(Path.Combine(root, "pdfs", "88.pdf")), Is.True);

        var failingQueue = new LocalSagaQueue();
        var failing = new LocalSagaWorker(
            failingQueue,
            new LocalSagaProcessor(new ThrowingSagaStore(), NullLogger<LocalSagaProcessor>.Instance),
            NullLogger<LocalSagaWorker>.Instance);
        await failing.StartAsync(CancellationToken.None);
        await failingQueue.EnqueueAsync(new SagaWorkItem { VentaId = Guid.NewGuid(), Remesa = 89, SoldAtUtc = DateTime.UtcNow }, CancellationToken.None);
        await Task.Delay(150);
        await failing.StopAsync(CancellationToken.None);
        Assert.That(failing.ExecuteTask?.IsCompleted, Is.True);
    }

    [Test]
    public async Task SequenceOutsideTransaction_AndStartupVerifierFailureCatalog()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible.");

        var connection = SqlConnectionString();
        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>().UseSqlServer(connection).Options;
        await using (var db = new FastAndFuriousDbContext(options))
        {
            await db.Database.MigrateAsync();
            var sequence = new RemesaSequence(db);
            var next = await sequence.NextAsync(CancellationToken.None);
            Assert.That(next, Is.GreaterThanOrEqualTo(1000001));
        }

        await AssertVerifierFailureAsync("FastAndFuriousEmptyCov", migrate: false, seed: false, mutate: null, expected: "migraciones");
        await AssertVerifierFailureAsync("FastAndFuriousCityCov", migrate: true, seed: true, mutate: async db =>
        {
            var city = await db.Ciudades.FirstAsync(c => c.Codigo == "99001");
            db.Ciudades.Remove(city);
            db.Ciudades.Add(new Ciudad { Codigo = "00000", Nombre = "Cobertura", Departamento = "Test" });
            await db.SaveChangesAsync();
        }, expected: "Falta la ciudad");
        await AssertVerifierFailureAsync("FastAndFuriousParamCov", migrate: true, seed: true, mutate: async db =>
        {
            var param = await db.Parametros.FirstAsync(p => p.Clave == "IvaTasa");
            db.Parametros.Remove(param);
            await db.SaveChangesAsync();
        }, expected: "parámetro");
        await AssertVerifierFailureAsync("FastAndFuriousRangeCov", migrate: true, seed: true, mutate: async db =>
        {
            db.RangosValorDeclarado.RemoveRange(db.RangosValorDeclarado);
            await db.SaveChangesAsync();
        }, expected: "rangos");
        await AssertVerifierFailureAsync("FastAndFuriousCountCov", migrate: true, seed: true, mutate: async db =>
        {
            var city = await db.Ciudades.FirstAsync(c => c.Codigo == "99001");
            db.Ciudades.Remove(city);
            await db.SaveChangesAsync();
        }, expected: "ciudades");
    }

    [Test]
    public async Task DatabaseInitializer_WaitRetry_MarksFailedWhenSqlIsDown()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(
            "Server=127.0.0.1,1;Database=FastAndFurious;User Id=sa;Password=x;TrustServerCertificate=True;Encrypt=False;Connect Timeout=1",
            new FastAndFurious.Infrastructure.Security.JwtOptions
            {
                Secret = "local-dev-jwt-secret-key-32chars!!",
                Issuer = "FastAndFurious",
                Audience = "FastAndFurious.Spa"
            });
        await using var provider = services.BuildServiceProvider();
        var initializer = provider.GetRequiredService<DatabaseInitializer>();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(2500));
        Assert.That(
            async () => await initializer.InitializeAsync(cts.Token),
            Throws.InstanceOf<OperationCanceledException>());
        Assert.That(provider.GetRequiredService<IReadinessState>().IsReady, Is.False);
    }

    [Test]
    public async Task ApiListDefaults_InvalidSubject_AndDotEnvLoad()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible.");

        SetApiEnv();
        Environment.SetEnvironmentVariable("COVERAGE_DOTENV_NEW_KEY", null);
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = "operador", password = "Operador.2026!" });
        var loginJson = await login.Content.ReadAsStringAsync();
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK), loginJson);
        using var loginDoc = System.Text.Json.JsonDocument.Parse(loginJson);
        var token = loginDoc.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var list = await client.GetAsync("/api/ventas?page=0&pageSize=0");
        Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("not-a-guid"));
        using var badSubject = await client.PostAsJsonAsync("/api/auth/logout", new { });
        Assert.That(badSubject.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    private static async Task AssertVerifierFailureAsync(
        string database,
        bool migrate,
        bool seed,
        Func<FastAndFuriousDbContext, Task>? mutate,
        string expected)
    {
        var master = new SqlConnectionStringBuilder(SqlConnectionString()) { InitialCatalog = "master" }.ConnectionString;
        await using (var conn = new SqlConnection(master))
        {
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                IF DB_ID(N'{database}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{database}];
                END
                CREATE DATABASE [{database}];
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        var cs = new SqlConnectionStringBuilder(SqlConnectionString()) { InitialCatalog = database }.ConnectionString;
        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>().UseSqlServer(cs).Options;
        await using var db = new FastAndFuriousDbContext(options);
        if (migrate)
        {
            await db.Database.MigrateAsync();
        }

        if (seed)
        {
            await new DataSeeder(db, new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher(), TimeProvider.System)
                .SeedAsync(CancellationToken.None);
        }

        if (mutate is not null)
        {
            await mutate(db);
        }

        Assert.That(
            async () => await new StartupVerifier(db, new FastAndFurious.Infrastructure.Security.IdentityPasswordHasher())
                .VerifyAsync(CancellationToken.None),
            Throws.TypeOf<StartupVerificationException>().And.Message.Contains(expected).IgnoreCase);
    }

    private static string CreateToken(string subject)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("local-dev-jwt-secret-key-32chars!!"));
        var token = new JwtSecurityToken(
            issuer: "FastAndFurious",
            audience: "FastAndFurious.Spa",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, subject),
                new Claim(ClaimTypes.NameIdentifier, subject)
            ],
            expires: DateTime.UtcNow.AddMinutes(10),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task WaitForPdfAsync(string root, long remesa)
    {
        var path = Path.Combine(root, "pdfs", $"{remesa}.pdf");
        for (var i = 0; i < 40; i++)
        {
            if (File.Exists(path))
            {
                return;
            }

            await Task.Delay(50);
        }
    }

    private static RegistrarVentaRequest ValidSale() => new()
    {
        OrigenCiudadCodigo = "11001",
        DestinoCiudadCodigo = "05001",
        Remitente = Party(),
        Destinatario = Party(),
        Paquete = new PaqueteDto { LargoM = 0.2m, AnchoM = 0.2m, AltoM = 0.2m, PesoKg = 4m, ValorDeclarado = 80000m }
    };

    private static ParteDto Party() => new()
    {
        TipoDocumento = "CC",
        NumeroDocumento = "1234567890",
        PrimerNombre = "Ana",
        PrimerApellido = "Perez",
        Direccion = "Calle 1 # 2-3",
        Telefono = "3001234567"
    };

    private static void SetApiEnv()
    {
        Environment.SetEnvironmentVariable("SWAGGER_ENABLED", "false");
        Environment.SetEnvironmentVariable("AUTH_RETRY_MAX_ATTEMPTS", "3");
        Environment.SetEnvironmentVariable("AUTH_RETRY_BASE_DELAY_MS", "200");
        Environment.SetEnvironmentVariable("JWT_SECRET", "local-dev-jwt-secret-key-32chars!!");
        Environment.SetEnvironmentVariable("JWT_ISSUER", "FastAndFurious");
        Environment.SetEnvironmentVariable("JWT_AUDIENCE", "FastAndFurious.Spa");
        Environment.SetEnvironmentVariable("COOKIE_SECURE", "false");
        Environment.SetEnvironmentVariable("COOKIE_SAMESITE", "Lax");
        TestEncryptedConnection.ApplyToEnvironment();
    }

    private static string SqlConnectionString() => TestEncryptedConnection.Plaintext;

    private static async Task<bool> SqlAvailableAsync()
    {
        try
        {
            await using var connection = new SqlConnection(SqlConnectionString());
            await connection.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private sealed class DroppingSales : IVentaRepository
    {
        public Task AddAsync(Venta venta, CancellationToken ct) => Task.CompletedTask;
        public Task<Venta?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<Venta?>(null);
        public Task<(IReadOnlyList<Venta> Items, int Total)> ListAsync(int page, int pageSize, long? remesa, CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<Venta>, int)>(([], 0));
    }

    private sealed class NoOpUow : IUnitOfWork
    {
        public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class ThrowingSagaStore : ISagaStore
    {
        public Task<bool> HasCompletedAsync(long remesa, string etapa, CancellationToken ct) =>
            throw new InvalidOperationException("store-down");
        public Task MarkCompletedAsync(long remesa, string etapa, string? detail, CancellationToken ct) => Task.CompletedTask;
        public Task WritePdfAsync(long remesa, byte[] pdf, CancellationToken ct) => Task.CompletedTask;
        public Task WriteDeadLetterAsync(long remesa, string etapa, string error, int attempts, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<SagaStageRecord>> ListCompletedAsync(long remesa, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<SagaStageRecord>>([]);
    }
}
