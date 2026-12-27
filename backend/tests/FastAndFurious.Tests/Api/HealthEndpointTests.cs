using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Tests;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FastAndFurious.Tests.Api;

[TestFixture]
public sealed class HealthEndpointTests
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    [Test]
    public async Task HealthLive_WhenDatabaseCheckIsUnhealthy_ReturnsLiveWithoutDatabase()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para arrancar la API.");

        using var factory = CreateFactoryWithUnhealthyDatabase();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<LiveResponse>>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.True);
        Assert.That(body.HttpCode, Is.EqualTo(200));
        Assert.That(body.Data, Is.Not.Null);
        Assert.That(body.Data!.Status, Is.EqualTo("live"));
        Assert.That(body.Message, Is.EqualTo("Vivo"));
    }

    [Test]
    public async Task HealthLive_WhenSelfCheckIsUnhealthy_Returns503()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para arrancar la API.");

        using var factory = CreateFactoryWithUnhealthySelf();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/live");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(503));
        Assert.That(body.Message, Is.EqualTo("El proceso no está vivo."));
    }

    [Test]
    public async Task HealthReady_AfterStartup_KeepsDockerContract()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready");
        var json = await response.Content.ReadAsStringAsync();
        var body = JsonSerializer.Deserialize<ApiResponse<ReadyResponse>>(json, Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.True);
        Assert.That(body.HttpCode, Is.EqualTo(200));
        Assert.That(body.Message, Is.EqualTo("Lista"));
        Assert.That(body.Data, Is.Not.Null);
        Assert.That(body.Data!.Status, Is.EqualTo("ready"));
        Assert.That(json, Does.Contain("\"status\":\"ready\""));
    }

    [Test]
    public async Task HealthReady_WhenDatabaseIsDown_Returns503()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para arrancar la API.");

        using var factory = CreateFactoryWithUnhealthyDatabase();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(503));
        Assert.That(body.Message, Is.EqualTo("SQL Server no responde."));
    }

    [Test]
    public async Task HealthReady_WhenSeedVerificationFails_Returns503()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        factory.Services.GetRequiredService<IReadinessState>().MarkFailed("El usuario de prueba no está sembrado.");
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(503));
        Assert.That(body.Message, Is.EqualTo("El usuario de prueba no está sembrado."));
    }

    [Test]
    public async Task HealthAggregate_IncludesDatabaseEntry()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<HealthReportResponse>>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.True);
        Assert.That(body.HttpCode, Is.EqualTo(200));
        Assert.That(body.Data, Is.Not.Null);
        Assert.That(body.Data!.Status, Is.EqualTo("Healthy"));
        Assert.That(body.Data.Entries.ContainsKey("database"), Is.True);
        Assert.That(body.Data.Entries["database"].Status, Is.EqualTo("Healthy"));
        Assert.That(body.Data.Entries.ContainsKey("self"), Is.True);
        Assert.That(body.Data.Entries.ContainsKey("startup"), Is.True);
    }

    [Test]
    public async Task HealthAggregate_WhenDatabaseIsDown_Returns503AndDatabaseEntry()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para arrancar la API.");

        using var factory = CreateFactoryWithUnhealthyDatabase();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<HealthReportResponse>>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(503));
        Assert.That(body.Data, Is.Not.Null);
        Assert.That(body.Data!.Entries.ContainsKey("database"), Is.True);
        Assert.That(body.Data.Entries["database"].Status, Is.EqualTo("Unhealthy"));
        Assert.That(body.Errors, Does.Contain("database"));
    }

    [Test]
    public async Task DatabaseHealthCheck_WhenSqlUnreachable_IsUnhealthy()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<FastAndFuriousDbContext>(options =>
            options.UseSqlServer(
                "Server=127.0.0.1,1;Database=FastAndFurious;User Id=sa;Password=x;TrustServerCertificate=True;Encrypt=False;Connect Timeout=1"));
        services.AddHealthChecks().AddDbContextCheck<FastAndFuriousDbContext>("database");
        await using var provider = services.BuildServiceProvider();

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.That(report.Status, Is.EqualTo(HealthStatus.Unhealthy));
        Assert.That(report.Entries.ContainsKey("database"), Is.True);
        Assert.That(report.Entries["database"].Status, Is.EqualTo(HealthStatus.Unhealthy));
    }

    [Test]
    public async Task HealthEndpoints_AreDocumentedInSwagger()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        SetEnv();
        Environment.SetEnvironmentVariable("SWAGGER_ENABLED", "true");
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var swagger = await client.GetAsync("/swagger/v1/swagger.json");
        var json = await swagger.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(json);
        var paths = document.RootElement.GetProperty("paths");

        Assert.That(swagger.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(paths.TryGetProperty("/health/live", out _), Is.True);
        Assert.That(paths.TryGetProperty("/health/ready", out _), Is.True);
        Assert.That(paths.TryGetProperty("/health", out _), Is.True);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        SetEnv();
        return new WebApplicationFactory<Program>();
    }

    private static WebApplicationFactory<Program> CreateFactoryWithUnhealthyDatabase() =>
        CreateFactoryReplacingCheck("database", ["ready"], "SQL Server no responde.");

    private static WebApplicationFactory<Program> CreateFactoryWithUnhealthySelf() =>
        CreateFactoryReplacingCheck("self", ["live"], "El proceso no está vivo.");

    private static WebApplicationFactory<Program> CreateFactoryReplacingCheck(
        string name,
        string[] tags,
        string description)
    {
        SetEnv();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.Configure<HealthCheckServiceOptions>(options =>
                {
                    var existing = options.Registrations.Single(registration => registration.Name == name);
                    options.Registrations.Remove(existing);
                    options.Registrations.Add(new HealthCheckRegistration(
                        name,
                        _ => new UnhealthyNamedCheck(description),
                        HealthStatus.Unhealthy,
                        tags));
                });
            });
        });
    }

    private static void SetEnv()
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

    private static async Task<bool> SqlAvailableAsync()
    {
        try
        {
            SetEnv();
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

    private sealed class UnhealthyNamedCheck : IHealthCheck
    {
        private readonly string _description;

        public UnhealthyNamedCheck(string description)
        {
            _description = description;
        }

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Unhealthy(_description));
    }
}
