using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FastAndFurious.Application.Contracts;
using FastAndFurious.Tests;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FastAndFurious.Tests.Api;

[TestFixture]
public sealed class ApiContractTests
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    [Test]
    [Category("Oficial")]
    public async Task BusinessEndpoint_WithoutJwt_Returns401Wrapped()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/ciudades");
        var body = await response.Content.ReadFromJsonAsync<ApiResponse>(Json);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(body, Is.Not.Null);
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(401));
    }

    [Test]
    public async Task HealthReady_AfterStartup_ReturnsReady()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready");
        var json = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(json, Does.Contain("succeeded"));
        Assert.That(json, Does.Contain("ready"));
    }

    [Test]
    public async Task Login_ThenQuoteOfficialExample_ReturnsWrappedTotals()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = "operador", password = "Operador.2026!" });
        var loginBody = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>(Json);
        Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginBody!.Data!.AccessToken);

        using var quote = await client.PostAsJsonAsync("/api/cotizaciones", SampleQuote(4m, 80000m, 0.4m, 0.3m, 0.2m));
        var quoteBody = await quote.Content.ReadFromJsonAsync<ApiResponse<LiquidacionResponse>>(Json);

        Assert.That(quote.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(quoteBody!.Data!.Total, Is.EqualTo(54085.50m));
    }

    [Test]
    public async Task AuthenticatedFlow_LoginQuoteSaleListAndGet_Succeeds()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = await AuthenticatedClientAsync(factory);

        using var cities = await client.GetAsync("/api/ciudades");
        using var parameters = await client.GetAsync("/api/parametros");
        Assert.That(cities.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(parameters.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var sale = await client.PostAsJsonAsync("/api/ventas", SampleQuote(4m, 80000m, 0.4m, 0.3m, 0.2m));
        var saleBody = await sale.Content.ReadFromJsonAsync<ApiResponse<VentaResponse>>(Json);
        Assert.That(sale.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(saleBody!.Data!.RemittanceNumber, Is.GreaterThanOrEqualTo(1000001));

        using var list = await client.GetAsync($"/api/ventas?page=1&pageSize=10&remesa={saleBody.Data.RemittanceNumber}");
        using var get = await client.GetAsync($"/api/ventas/{saleBody.Data.Id}");
        using var missing = await client.GetAsync($"/api/ventas/{Guid.NewGuid()}");
        using var bad = await client.PostAsJsonAsync("/api/cotizaciones", new { origenCiudadCodigo = "11001" });
        using var volume = await client.PostAsJsonAsync("/api/cotizaciones", SampleQuote(4m, 80000m, 1.1m, 1.1m, 1.0m));
        using var refresh = await client.PostAsJsonAsync("/api/auth/refresh", new { });
        using var logout = await client.PostAsJsonAsync("/api/auth/logout", new { });
        using var invalidLogin = await client.PostAsJsonAsync("/api/auth/login", new { userName = "operador", password = "mala" });

        Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(get.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(missing.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(bad.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((int)volume.StatusCode, Is.EqualTo(422));
        Assert.That(refresh.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(logout.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(invalidLogin.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Swagger_WhenEnabled_IsReachable()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        SetEnv();
        Environment.SetEnvironmentVariable("SWAGGER_ENABLED", "true");
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var swagger = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.That(swagger.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    [Category("Oficial")]
    public async Task Quote_DeclaredValue1500001_Returns422()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para la prueba de API.");

        using var factory = CreateFactory();
        using var client = await AuthenticatedClientAsync(factory);
        using var quote = await client.PostAsJsonAsync("/api/cotizaciones", SampleQuote(4m, 1500001m, 0.2m, 0.2m, 0.2m));
        var body = await quote.Content.ReadFromJsonAsync<ApiResponse>(Json);

        Assert.That((int)quote.StatusCode, Is.EqualTo(422));
        Assert.That(body!.Succeeded, Is.False);
        Assert.That(body.HttpCode, Is.EqualTo(422));
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        SetEnv();
        return new WebApplicationFactory<Program>();
    }

    private static async Task<HttpClient> AuthenticatedClientAsync(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { userName = "operador", password = "Operador.2026!" });
        var loginBody = await login.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginBody!.Data!.AccessToken);
        return client;
    }

    private static object SampleQuote(decimal peso, decimal valor, decimal l, decimal a, decimal h) => new
    {
        origenCiudadCodigo = "11001",
        destinoCiudadCodigo = "05001",
        remitente = Party(),
        destinatario = Party(),
        paquete = new { largoM = l, anchoM = a, altoM = h, pesoKg = peso, valorDeclarado = valor }
    };

    private static object Party() => new
    {
        tipoDocumento = "CC",
        numeroDocumento = "1234567890",
        primerNombre = "Ana",
        primerApellido = "Perez",
        direccion = "Calle 1 # 2-3",
        telefono = "3001234567"
    };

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
}
