using Microsoft.AspNetCore.Authorization;

namespace Platform.Authentication.Realms;

/// <summary>Kiểm claim <c>realm</c>. Danh tính máy (API key, Basic) không mang realm nên không đạt.</summary>
public sealed class RealmAuthorizationHandler : AuthorizationHandler<RealmRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, RealmRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return Task.CompletedTask;

        var realm = AccessTokenRealm.GetRealm(context.User);
        var allowed = realm is not null
            && requirement.Realms.Any(item => string.Equals(item, realm, StringComparison.OrdinalIgnoreCase));
        if (allowed)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
