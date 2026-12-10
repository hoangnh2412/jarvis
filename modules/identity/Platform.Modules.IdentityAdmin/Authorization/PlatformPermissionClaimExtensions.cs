using Microsoft.AspNetCore.Identity;
using Platform.Authentication.Identity.Domain;
using Platform.Modules.IdentityAdmin.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

public static class PlatformPermissionClaimExtensions
{
    public static IReadOnlyCollection<string> GetPlatformPermissionCodes(IPermissionCatalogProvider catalog) =>
        catalog.GetAllPermissions()
            .Select(permission => permission.Code)
            .Where(PlatformPermissionCodes.IsPlatformCode)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    public static async Task EnsurePlatformPermissionClaimsAsync(
        this UserManager<User> users,
        User user,
        IEnumerable<string> platformPermissionCodes,
        CancellationToken cancellationToken = default)
    {
        foreach (var code in platformPermissionCodes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var claims = await users.GetClaimsAsync(user).ConfigureAwait(false);
            if (claims.Any(claim =>
                    string.Equals(claim.Type, PermissionCatalog.ClaimType, StringComparison.Ordinal)
                    && string.Equals(claim.Value, code, StringComparison.Ordinal)))
            {
                continue;
            }

            var added = await users
                .AddClaimAsync(user, new System.Security.Claims.Claim(PermissionCatalog.ClaimType, code))
                .ConfigureAwait(false);
            if (!added.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không gán được claim {code} cho user {user.UserName}: "
                    + string.Join("; ", added.Errors.Select(error => error.Description)));
            }
        }
    }
}