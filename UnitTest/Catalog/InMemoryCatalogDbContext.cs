using Microsoft.EntityFrameworkCore;
using Platform.Catalog;

namespace UnitTest.Catalog;

/// <summary>
/// In-memory test double implementing <see cref="ICatalogDbContext"/>.
/// Uses EF Core InMemory provider so LINQ-to-Objects works with DbSet queries.
/// </summary>
public sealed class InMemoryCatalogDbContext : DbContext, ICatalogDbContext
{
    public DbSet<CatalogGroupEntity> CatalogGroups => Set<CatalogGroupEntity>();
    public DbSet<CatalogItemEntity> CatalogItems => Set<CatalogItemEntity>();

    public InMemoryCatalogDbContext()
        : base(CreateOptions())
    {
    }

    private static DbContextOptions CreateOptions()
    {
        return new DbContextOptionsBuilder<InMemoryCatalogDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CatalogGroupEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Code).IsRequired();
        });

        modelBuilder.Entity<CatalogItemEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.GroupCode).IsRequired();
            e.Property(x => x.Code).IsRequired();
        });
    }

    /// <summary>
    /// Seed the context with groups and items for testing.
    /// </summary>
    public void Seed(IEnumerable<CatalogGroupEntity> groups, IEnumerable<CatalogItemEntity> items)
    {
        CatalogGroups.AddRange(groups);
        CatalogItems.AddRange(items);
        SaveChanges();
    }

    /// <summary>
    /// Seed a single group.
    /// </summary>
    public void SeedGroup(CatalogGroupEntity group)
    {
        CatalogGroups.Add(group);
        SaveChanges();
    }

    /// <summary>
    /// Seed a single item.
    /// </summary>
    public void SeedItem(CatalogItemEntity item)
    {
        CatalogItems.Add(item);
        SaveChanges();
    }
}
