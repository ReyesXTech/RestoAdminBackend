using RestoAdmin.Application.Features.Auth;

namespace RestoAdmin.API.Auth;

/// <summary>
/// Cookies de sesión del dashboard.
///
/// - ra_access: JWT de acceso, httpOnly, path "/" (lo necesitan todas las APIs).
/// - ra_refresh: token rotativo, httpOnly, path "/api/auth" (solo viaja a auth).
///
/// httpOnly = JavaScript no puede leerlas, así que un XSS no se lleva la sesión.
/// SameSite=Lax = no viajan desde sitios de terceros (mitiga CSRF en el navegador).
/// </summary>
public static class AuthCookies
{
    public const string Access = "ra_access";
    public const string Refresh = "ra_refresh";

    private const string RefreshPath = "/api/auth";

    public static void Set(HttpResponse response, LoginResponse result, bool secure)
    {
        response.Cookies.Append(Access, result.AccessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = result.AccessTokenExpiresAtUtc
        });

        response.Cookies.Append(Refresh, result.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = RefreshPath,
            Expires = result.RefreshTokenExpiresAtUtc
        });
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(Access, new CookieOptions { Path = "/", SameSite = SameSiteMode.Lax });
        response.Cookies.Delete(Refresh, new CookieOptions { Path = RefreshPath, SameSite = SameSiteMode.Lax });
    }
}
