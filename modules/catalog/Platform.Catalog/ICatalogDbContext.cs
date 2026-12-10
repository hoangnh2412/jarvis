using Microsoft.EntityFrameworkCore;

namespace Platform.Catalog;

/// <summary>
/// Interface for DbContext that hosts Catalog tables.
/// Host DbContext implements this to expose Catalog DbSets.
/// Defined in Platform.Catalog (domain) so domain services can query without
/// a circular reference to Platform.Catalog.EntityFramework.
/// </summary>
public interface ICatalogDbContext
{
    DbSet<CatalogGroupEntity> CatalogGroups { get; }

    DbSet<CatalogItemEntity> CatalogItems { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
