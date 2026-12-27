namespace FastAndFurious.Api.Auth;

/// <summary>Cookie HttpOnly del refresh token de un solo uso.</summary>
public static class RefreshCookie
{
    /// <summary>Nombre de la cookie de refresh.</summary>
    public const string Name = "refreshToken";

    /// <summary>Escribe la cookie de refresh con expiración UTC.</summary>
    public static void Append(HttpResponse response, string token, DateTime expiresAtUtc)
    {
        response.Cookies.Append(Name, token, BuildOptions(expiresAtUtc));
    }

    /// <summary>Borra la cookie de refresh.</summary>
    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(Name, BuildOptions(DateTime.UtcNow.AddDays(-1)));
    }

    /// <summary>Lee el refresh crudo de la cookie, o null si no existe.</summary>
    public static string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(Name, out var value) ? value : null;

    private static CookieOptions BuildOptions(DateTime expiresAtUtc)
    {
        var secure = !string.Equals(Environment.GetEnvironmentVariable("COOKIE_SECURE"), "false", StringComparison.OrdinalIgnoreCase);
        var sameSiteRaw = Environment.GetEnvironmentVariable("COOKIE_SAMESITE") ?? "Strict";
        var sameSite = sameSiteRaw.Equals("None", StringComparison.OrdinalIgnoreCase)
            ? SameSiteMode.None
            : sameSiteRaw.Equals("Lax", StringComparison.OrdinalIgnoreCase)
                ? SameSiteMode.Lax
                : SameSiteMode.Strict;

        return new CookieOptions
        {
            HttpOnly = true,
            Secure = secure || sameSite == SameSiteMode.None,
            SameSite = sameSite,
            Expires = new DateTimeOffset(DateTime.SpecifyKind(expiresAtUtc, DateTimeKind.Utc)),
            Path = "/",
            IsEssential = true
        };
    }
}
