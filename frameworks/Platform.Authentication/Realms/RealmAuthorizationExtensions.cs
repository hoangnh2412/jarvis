using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Platform.Authentication.Realms;

public static class RealmAuthorizationExtensions
{
    /// <summary>
    /// Đăng ký policy <see cref="RealmPolicies.App"/>, <see cref="RealmPolicies.Platform"/>, <see cref="RealmPolicies.Any"/>
    /// và filter MVC toàn cục <see cref="ReadOnlyRequestFilter"/> (ADR 2026-11-19 realm-scope-lock D4).
    /// </summary>
    public static IServiceCollection AddRealmAuthorization(this IServiceCollection services)
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAuthorizationHandler, RealmAuthorizationHandler>());
        services.Replace(ServiceDescriptor.Singleton<IAuthorizationMiddlewareResultHandler, RealmAuthorizationResultHandler>());
        services.AddAuthorization(options =>
        {
            options.AddPolicy(RealmPolicies.App, policy => policy.AddRequirements(new RealmRequirement(AccessTokenRealm.App)));
            options.AddPolicy(RealmPolicies.Platform, policy => policy.AddRequirements(new RealmRequirement(AccessTokenRealm.Platform)));
            options.AddPolicy(
                RealmPolicies.Any,
                policy => policy.AddRequirements(new RealmRequirement(AccessTokenRealm.App, AccessTokenRealm.Platform)));
        });
        services.Configure<MvcOptions>(options => options.Filters.Add<ReadOnlyRequestFilter>(ReadOnlyRequestFilter.Order));
        return services;
    }
}
