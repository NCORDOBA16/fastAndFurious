using System.Net;
using System.Security.Cryptography;
using FastAndFurious.Api.Configuration;
using FastAndFurious.Infrastructure.Persistence;
using FastAndFurious.Infrastructure.Security;
using FastAndFurious.Tests;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FastAndFurious.Tests.Infrastructure;

[TestFixture]
public sealed class ConnectionStringProtectorTests
{
    private const string SamplePlaintext =
        "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False";

    [Test]
    public void EncryptDecrypt_Roundtrip_ReturnsOriginalPlaintext()
    {
        var protector = new AesGcmConnectionStringProtector();
        var key = AesGcmConnectionStringProtector.DecodeKey(TestEncryptedConnection.KeyBase64);

        var payload = protector.Encrypt(SamplePlaintext, key);
        var decrypted = protector.Decrypt(payload, key);

        Assert.That(decrypted, Is.EqualTo(SamplePlaintext));
        Assert.That(payload, Is.Not.EqualTo(SamplePlaintext));
        Assert.That(Convert.FromBase64String(payload).Length, Is.GreaterThanOrEqualTo(
            AesGcmConnectionStringProtector.NonceSizeBytes + AesGcmConnectionStringProtector.TagSizeBytes));
    }

    [Test]
    public void Decrypt_WrongKey_ThrowsInvalidOperationException()
    {
        var protector = new AesGcmConnectionStringProtector();
        var key = AesGcmConnectionStringProtector.DecodeKey(TestEncryptedConnection.KeyBase64);
        var payload = protector.Encrypt(SamplePlaintext, key);

        var otherKey = new byte[AesGcmConnectionStringProtector.KeySizeBytes];
        RandomNumberGenerator.Fill(otherKey);

        Assert.That(
            () => protector.Decrypt(payload, otherKey),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("No se pudo descifrar"));
    }

    [Test]
    public void ConnectionString_MissingCiphertext_ThrowsInvalidOperationException()
    {
        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        try
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", null);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", TestEncryptedConnection.KeyBase64);

            Assert.That(
                () => RequiredEnvironment.ConnectionString(),
                Throws.TypeOf<InvalidOperationException>().And.Message.Contains("CONNECTIONSTRING_CIPHERTEXT"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);
        }
    }

    [Test]
    public void ConnectionString_MissingKey_ThrowsInvalidOperationException()
    {
        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        try
        {
            TestEncryptedConnection.ApplyToEnvironment();
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", null);

            Assert.That(
                () => RequiredEnvironment.ConnectionString(),
                Throws.TypeOf<InvalidOperationException>().And.Message.Contains("CONNECTIONSTRING_AES_KEY"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);
        }
    }

    [Test]
    public void ConnectionString_DoesNotFallBackToPlaintextEnvironmentVariables()
    {
        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        var previousPlain = Environment.GetEnvironmentVariable("ConnectionStrings__SqlServer");
        var previousAlt = Environment.GetEnvironmentVariable("SQLSERVER_CONNECTION_STRING");
        try
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", null);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", null);
            Environment.SetEnvironmentVariable("ConnectionStrings__SqlServer", SamplePlaintext);
            Environment.SetEnvironmentVariable("SQLSERVER_CONNECTION_STRING", SamplePlaintext);

            Assert.That(
                () => RequiredEnvironment.ConnectionString(),
                Throws.TypeOf<InvalidOperationException>());
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);
            Environment.SetEnvironmentVariable("ConnectionStrings__SqlServer", previousPlain);
            Environment.SetEnvironmentVariable("SQLSERVER_CONNECTION_STRING", previousAlt);
        }
    }

    [Test]
    public void ConnectionString_ValidEnvironment_ReturnsDecryptedPlaintext()
    {
        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        try
        {
            TestEncryptedConnection.ApplyToEnvironment();

            Assert.That(RequiredEnvironment.ConnectionString(), Is.EqualTo(SamplePlaintext));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);
        }
    }

    [Test]
    public async Task Startup_UsesDecryptedConnectionString()
    {
        Assert.That(await SqlAvailableAsync(), Is.True, "SQL Server no está disponible para arrancar la API.");

        SetApiEnv();
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/health/ready");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FastAndFuriousDbContext>();
        var used = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString());
        var expected = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(SamplePlaintext);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(used.DataSource, Is.EqualTo(expected.DataSource));
        Assert.That(used.InitialCatalog, Is.EqualTo(expected.InitialCatalog));
        Assert.That(used.UserID, Is.EqualTo(expected.UserID));
        Assert.That(Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT"), Is.Not.EqualTo(SamplePlaintext));
    }

    [Test]
    public void DecodeKey_InvalidBase64OrWrongLength_Throws()
    {
        Assert.That(
            () => AesGcmConnectionStringProtector.DecodeKey("no-es-base64"),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("Base64"));
        Assert.That(
            () => AesGcmConnectionStringProtector.DecodeKey(Convert.ToBase64String(new byte[16])),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("32 bytes"));
        Assert.That(
            () => AesGcmConnectionStringProtector.DecodeKey(" "),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("CONNECTIONSTRING_AES_KEY"));
    }

    [Test]
    public void Decrypt_InvalidPayload_Throws()
    {
        var protector = new AesGcmConnectionStringProtector();
        var key = AesGcmConnectionStringProtector.DecodeKey(TestEncryptedConnection.KeyBase64);

        Assert.That(
            () => protector.Decrypt("@@@", key),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("Base64"));
        Assert.That(
            () => protector.Decrypt(Convert.ToBase64String(new byte[8]), key),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("formato inválido"));
        Assert.That(
            () => protector.Decrypt(Convert.ToBase64String(new byte[40]), new byte[8]),
            Throws.TypeOf<InvalidOperationException>().And.Message.Contains("32 bytes"));
        Assert.That(
            () => protector.Encrypt(" ", key),
            Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    public void DesignTimeFactory_UsesDecryptedConnectionString()
    {
        var previousCipher = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        var previousKey = Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY");
        try
        {
            TestEncryptedConnection.ApplyToEnvironment();
            using var db = new FastAndFuriousDbContextFactory().CreateDbContext([]);
            var used = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(db.Database.GetConnectionString());
            var expected = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(SamplePlaintext);
            Assert.That(used.DataSource, Is.EqualTo(expected.DataSource));
            Assert.That(used.InitialCatalog, Is.EqualTo(expected.InitialCatalog));
            Assert.That(used.UserID, Is.EqualTo(expected.UserID));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", previousCipher);
            Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", previousKey);
        }
    }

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

    private static async Task<bool> SqlAvailableAsync()
    {
        try
        {
            await using var connection = new Microsoft.Data.SqlClient.SqlConnection(TestEncryptedConnection.Plaintext);
            await connection.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
