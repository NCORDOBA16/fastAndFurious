using FastAndFurious.Infrastructure.Security;

namespace FastAndFurious.Api.Configuration;

/// <summary>Lee variables de entorno obligatorias. No aplica defaults silenciosos.</summary>
public static class RequiredEnvironment
{
    /// <summary>Devuelve el valor de la variable o lanza si falta.</summary>
    public static string Require(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"La variable de entorno {name} es obligatoria.");
        }

        return value;
    }

    /// <summary>Devuelve un entero positivo obligatorio.</summary>
    public static int RequireInt(string name)
    {
        var raw = Require(name);
        if (!int.TryParse(raw, out var value) || value <= 0)
        {
            throw new InvalidOperationException($"La variable de entorno {name} debe ser un entero positivo.");
        }

        return value;
    }

    /// <summary>Swagger queda encendido solo si SWAGGER_ENABLED es true. Si la variable no existe, false.</summary>
    public static bool IsSwaggerEnabled()
    {
        var raw = Environment.GetEnvironmentVariable("SWAGGER_ENABLED");
        return string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Descifra la cadena SQL Server desde CONNECTIONSTRING_CIPHERTEXT y CONNECTIONSTRING_AES_KEY.
    /// No acepta una cadena en claro ni una clave por defecto.
    /// </summary>
    public static string ConnectionString()
    {
        return AesGcmConnectionStringProtector.DecryptFromEnvironment();
    }

    /// <summary>Opciones JWT leídas de JWT_SECRET, JWT_ISSUER y JWT_AUDIENCE.</summary>
    public static JwtOptions Jwt()
    {
        return new JwtOptions
        {
            Secret = Require("JWT_SECRET"),
            Issuer = Require("JWT_ISSUER"),
            Audience = Require("JWT_AUDIENCE"),
            AccessTokenMinutes = 15
        };
    }
}
