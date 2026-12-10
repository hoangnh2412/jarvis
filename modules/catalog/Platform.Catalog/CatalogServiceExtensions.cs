using Microsoft.Extensions.DependencyInjection;
using Platform.Catalog.Contracts;

namespace Platform.Catalog;

/// <summary>
/// DI registration for Catalog domain services.
/// </summary>
public static class CatalogServiceExtensions
{
    /// <summary>
    /// Register Catalog domain services:
    /// <list type="bullet">
    ///   <item><see cref="ICatalogReader"/> → <see cref="CatalogCacheService"/> (decorator over <see cref="CatalogMergeService"/>)</item>
    ///   <item><see cref="ICatalogWriter"/> → <see cref="CatalogWriteService"/></item>
    ///   <item><see cref="CatalogUsageGuard"/> — scoped</item>
    ///   <item><see cref="CycleValidator"/> — scoped</item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddCatalogServices(this IServiceCollection services)
    {
        // Core merge service (not registered as ICatalogReader — cache decorator sits in front)
        services.AddScoped<CatalogMergeService>();

        // Cache decorator
        services.AddScoped<CatalogCacheService>();
        services.AddScoped<ICatalogReader>(sp => sp.GetRequiredService<CatalogCacheService>());

        // Writer
        services.AddScoped<ICatalogWriter, CatalogWriteService>();

        // Guards / validators
        services.AddScoped<CatalogUsageGuard>();
        services.AddScoped<CycleValidator>();

        return services;
    }
}
