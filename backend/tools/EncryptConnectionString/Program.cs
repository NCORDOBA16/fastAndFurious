using System.Security.Cryptography;
using FastAndFurious.Infrastructure.Security;

if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
{
    Console.WriteLine("Uso:");
    Console.WriteLine("  dotnet run --project tools/EncryptConnectionString -- --plaintext \"<cadena SQL>\"");
    Console.WriteLine("  dotnet run --project tools/EncryptConnectionString -- --plaintext \"<cadena SQL>\" --key <Base64-32-bytes>");
    Console.WriteLine("  dotnet run --project tools/EncryptConnectionString -- --generate-key");
    Console.WriteLine();
    Console.WriteLine("Salida: CONNECTIONSTRING_AES_KEY y CONNECTIONSTRING_CIPHERTEXT.");
    Console.WriteLine("Payload: Base64(nonce 12 bytes || ciphertext || tag 16 bytes), AES-256-GCM.");
    return 0;
}

if (args.Contains("--generate-key"))
{
    var generated = new byte[AesGcmConnectionStringProtector.KeySizeBytes];
    RandomNumberGenerator.Fill(generated);
    Console.WriteLine($"CONNECTIONSTRING_AES_KEY={Convert.ToBase64String(generated)}");
    return 0;
}

var plaintext = ReadOption(args, "--plaintext");
if (string.IsNullOrWhiteSpace(plaintext))
{
    Console.Error.WriteLine("Falta --plaintext con la cadena de conexión en claro.");
    return 1;
}

var keyBase64 = ReadOption(args, "--key");
byte[] key;
if (string.IsNullOrWhiteSpace(keyBase64))
{
    key = new byte[AesGcmConnectionStringProtector.KeySizeBytes];
    RandomNumberGenerator.Fill(key);
    keyBase64 = Convert.ToBase64String(key);
}
else
{
    key = AesGcmConnectionStringProtector.DecodeKey(keyBase64);
}

var ciphertext = new AesGcmConnectionStringProtector().Encrypt(plaintext, key);
Console.WriteLine($"CONNECTIONSTRING_AES_KEY={keyBase64}");
Console.WriteLine($"CONNECTIONSTRING_CIPHERTEXT={ciphertext}");
return 0;

static string? ReadOption(string[] arguments, string name)
{
    for (var i = 0; i < arguments.Length - 1; i++)
    {
        if (string.Equals(arguments[i], name, StringComparison.OrdinalIgnoreCase))
        {
            return arguments[i + 1];
        }
    }

    return null;
}
