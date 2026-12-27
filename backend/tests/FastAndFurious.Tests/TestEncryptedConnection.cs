using FastAndFurious.Infrastructure.Security;

namespace FastAndFurious.Tests;

internal static class TestEncryptedConnection
{
    public const string Plaintext =
        "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False";

    public const string KeyBase64 = "aLq7Hd2v9M34lCK1Fn8mPh/zI95KQtFJix595EhFaGw=";

    public static string ResolvePlaintext() => Plaintext;

    public static void ApplyToEnvironment()
    {
        var key = AesGcmConnectionStringProtector.DecodeKey(KeyBase64);
        var ciphertext = new AesGcmConnectionStringProtector().Encrypt(ResolvePlaintext(), key);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_AES_KEY", KeyBase64);
        Environment.SetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT", ciphertext);
    }
}
