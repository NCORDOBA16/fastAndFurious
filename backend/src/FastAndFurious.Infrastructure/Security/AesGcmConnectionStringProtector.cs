using System.Security.Cryptography;
using System.Text;

namespace FastAndFurious.Infrastructure.Security;

/// <summary>
/// Cifra y descifra la cadena SQL con AES-256-GCM.
/// Payload Base64 = nonce (12 bytes) || ciphertext || tag (16 bytes).
/// </summary>
public sealed class AesGcmConnectionStringProtector
{
    /// <summary>Tamaño de clave AES-256.</summary>
    public const int KeySizeBytes = 32;

    /// <summary>Nonce GCM recomendado (96 bits).</summary>
    public const int NonceSizeBytes = 12;

    /// <summary>Tag de autenticación GCM (128 bits).</summary>
    public const int TagSizeBytes = 16;

    /// <summary>Cifra texto UTF-8 y devuelve el payload Base64.</summary>
    public string Encrypt(string plaintext, ReadOnlySpan<byte> key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plaintext);
        EnsureKey(key);

        var nonce = new byte[NonceSizeBytes];
        RandomNumberGenerator.Fill(nonce);

        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSizeBytes];

        using var aes = new AesGcm(key, TagSizeBytes);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var payload = new byte[NonceSizeBytes + cipherBytes.Length + TagSizeBytes];
        nonce.CopyTo(payload, 0);
        cipherBytes.CopyTo(payload, NonceSizeBytes);
        tag.CopyTo(payload, NonceSizeBytes + cipherBytes.Length);
        return Convert.ToBase64String(payload);
    }

    /// <summary>Descifra un payload Base64. No incluye secretos en los mensajes de error.</summary>
    public string Decrypt(string payloadBase64, ReadOnlySpan<byte> key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadBase64);
        EnsureKey(key);

        byte[] payload;
        try
        {
            payload = Convert.FromBase64String(payloadBase64);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("CONNECTIONSTRING_CIPHERTEXT no es Base64 válido.");
        }

        if (payload.Length < NonceSizeBytes + TagSizeBytes)
        {
            throw new InvalidOperationException("CONNECTIONSTRING_CIPHERTEXT tiene un formato inválido.");
        }

        var nonce = payload.AsSpan(0, NonceSizeBytes);
        var tag = payload.AsSpan(payload.Length - TagSizeBytes, TagSizeBytes);
        var cipherBytes = payload.AsSpan(NonceSizeBytes, payload.Length - NonceSizeBytes - TagSizeBytes);
        var plainBytes = new byte[cipherBytes.Length];

        try
        {
            using var aes = new AesGcm(key, TagSizeBytes);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException(
                "No se pudo descifrar CONNECTIONSTRING_CIPHERTEXT. Verifique CONNECTIONSTRING_AES_KEY y el payload.");
        }

        var plaintext = Encoding.UTF8.GetString(plainBytes);
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            throw new InvalidOperationException("La cadena de conexión descifrada está vacía.");
        }

        return plaintext;
    }

    /// <summary>Decodifica CONNECTIONSTRING_AES_KEY. Exige Base64 de 32 bytes.</summary>
    public static byte[] DecodeKey(string keyBase64)
    {
        if (string.IsNullOrWhiteSpace(keyBase64))
        {
            throw new InvalidOperationException("La variable de entorno CONNECTIONSTRING_AES_KEY es obligatoria.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(keyBase64.Trim());
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("CONNECTIONSTRING_AES_KEY no es Base64 válido.");
        }

        if (key.Length != KeySizeBytes)
        {
            throw new InvalidOperationException("CONNECTIONSTRING_AES_KEY debe ser Base64 de exactamente 32 bytes.");
        }

        return key;
    }

    /// <summary>
    /// Lee CONNECTIONSTRING_CIPHERTEXT y CONNECTIONSTRING_AES_KEY, descifra una vez y devuelve el texto plano.
    /// No aplica default de clave ni cae a una cadena en claro.
    /// </summary>
    public static string DecryptFromEnvironment()
    {
        var ciphertext = Environment.GetEnvironmentVariable("CONNECTIONSTRING_CIPHERTEXT");
        if (string.IsNullOrWhiteSpace(ciphertext))
        {
            throw new InvalidOperationException("La variable de entorno CONNECTIONSTRING_CIPHERTEXT es obligatoria.");
        }

        var key = DecodeKey(Environment.GetEnvironmentVariable("CONNECTIONSTRING_AES_KEY") ?? string.Empty);
        return new AesGcmConnectionStringProtector().Decrypt(ciphertext.Trim(), key);
    }

    private static void EnsureKey(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeySizeBytes)
        {
            throw new InvalidOperationException("La clave AES debe tener exactamente 32 bytes.");
        }
    }
}
