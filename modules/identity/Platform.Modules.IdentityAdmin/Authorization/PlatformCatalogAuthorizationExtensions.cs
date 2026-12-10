using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>
/// Đăng ký policy ASP.NET trùng mã quyền <c>Platform.*</c> (các class <see cref="Platform.Permissions.Abstractions.IPermissionDefinition"/> module Platform).
/// </summary>
public static class PlatformCatalogAuthorizationExtensions
{
    public static IServiceCollection AddPlatformCatalogAuthorizationPolicies(
        this IServiceCollection services,
        params Assembly[] permissionAssemblies)
    {
        services.AddScoped<IAuthorizationHandler, PlatformRootAuthorizationHandler>();

        var platformCodes = PermissionCatalogBuilder
            .Build(permissionAssemblies)
            .Where(descriptor => PlatformPermissionCodes.IsPlatformCode(descriptor.Code))
            .Select(descriptor => descriptor.Code)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        services.AddAuthorization(options =>
        {
            foreach (var code in platformCodes)
                AddRootPolicy(options, code);
        });

        return services;
    }

    private static void AddRootPolicy(AuthorizationOptions options, string permission) =>
        options.AddPolicy(permission, policy => policy.AddRequirements(new PlatformRootRequirement(permission)));
}