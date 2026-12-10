using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Platform.Catalog.EntityFramework;

/// <summary>
/// DI registration for Catalog EntityFramework layer.
/// </summary>
public static class CatalogEntityFrameworkExtensions
{
    /// <summary>
    /// Register Catalog EF services. <typeparamref name="TDbContext"/> must implement
    /// <see cref="ICatalogDbContext"/> and call
    /// <see cref="CatalogDbContextExtensions.ApplyPlatformCatalog"/> in OnModelCreating.
    /// </summary>
    public static IServiceCollection AddCatalogEntityFramework<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext, ICatalogDbContext
    {
        // Placeholder — repositories and EF-based readers will be registered here in later steps.
        return services;
    }
}
