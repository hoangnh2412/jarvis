using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Platform.Authentication;

/// <summary>
/// Claim <c>realm</c> trên access token (đăng nhập app tenant/org vs platform root).
/// </summary>
public static class AccessTokenRealm
{
    public const string ClaimType = "realm";

    public const string App = "app";

    public const string Platform = "platform";

    public static string? GetRealm(ClaimsPrincipal? principal) =>
        principal?.FindFirstValue(ClaimType);

    public static bool IsPlatform(ClaimsPrincipal? principal) =>
        principal?.Identity?.IsAuthenticated == true
        && string.Equals(GetRealm(principal), Platform, StringComparison.OrdinalIgnoreCase);

    public static bool IsApp(ClaimsPrincipal? principal) =>
        principal?.Identity?.IsAuthenticated == true
        && string.Equals(GetRealm(principal), App, StringComparison.OrdinalIgnoreCase);

    public static bool IsPlatform(HttpContext? context) => IsPlatform(context?.User);
}
