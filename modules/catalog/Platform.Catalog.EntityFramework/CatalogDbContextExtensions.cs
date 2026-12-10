using Microsoft.EntityFrameworkCore;

namespace Platform.Catalog.EntityFramework;

/// <summary>
/// Extension method to apply Catalog entity mappings to a ModelBuilder.
/// Pattern: host calls <c>modelBuilder.ApplyPlatformCatalog()</c> in OnModelCreating.
/// </summary>
public static class CatalogDbContextExtensions
{
    /// <summary>
    /// Map CatalogGroupEntity and CatalogItemEntity to PostgreSQL tables
    /// with snake_case naming and partial unique indexes for scope isolation.
    /// </summary>
    public static void ApplyPlatformCatalog(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        ConfigureCatalogGroup(modelBuilder);
        ConfigureCatalogItem(modelBuilder);
    }

    private static void ConfigureCatalogGroup(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogGroupEntity>(entity =>
        {
            entity.ToTable("catalog_group");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code).HasColumnName("code").IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").IsRequired();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id");
            entity.Property(e => e.OrgId).HasColumnName("org_id");
            entity.Property(e => e.ParentGroupCode).HasColumnName("parent_group_code");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            entity.Property(e => e.IsSystem).HasColumnName("is_system").HasDefaultValue(false);
            entity.Property(e => e.Metadata).HasColumnName("metadata").HasColumnType("jsonb");
            entity.Property(e => e.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");

            // Seed data (CAT-BR-032, CAT-BR-033)
            entity.HasData(CatalogSeedData.GetGroups());

            // Partial unique indexes — 3 scope tiers (SAD §3.1)
            entity.HasIndex(e => e.Code)
                .HasFilter("tenant_id IS NULL AND org_id IS NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_group_code_system");

            entity.HasIndex(e => new { e.Code, e.TenantId })
                .HasFilter("org_id IS NULL AND tenant_id IS NOT NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_group_code_tenant");

            entity.HasIndex(e => new { e.Code, e.TenantId, e.OrgId })
                .HasFilter("org_id IS NOT NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_group_code_org");
        });
    }

    private static void ConfigureCatalogItem(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogItemEntity>(entity =>
        {
            entity.ToTable("catalog_item");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.GroupCode).HasColumnName("group_code").IsRequired();
            entity.Property(e => e.Code).HasColumnName("code").IsRequired();
            entity.Property(e => e.Name).HasColumnName("name").IsRequired();
            entity.Property(e => e.TenantId).HasColumnName("tenant_id");
            entity.Property(e => e.OrgId).HasColumnName("org_id");
            entity.Property(e => e.ParentItemId).HasColumnName("parent_item_id");
            entity.Property(e => e.ParentInGroupItemId).HasColumnName("parent_in_group_item_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.Property(e => e.IsHidden).HasColumnName("is_hidden").HasDefaultValue(false);
            entity.Property(e => e.IsSystem).HasColumnName("is_system").HasDefaultValue(false);
            entity.Property(e => e.Metadata).HasColumnName("metadata").HasColumnType("jsonb");
            entity.Property(e => e.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");

            // Seed data (CAT-BR-032, CAT-BR-033)
            entity.HasData(CatalogSeedData.GetItems());

            // Partial unique indexes — 3 scope tiers (SAD §3.2)
            entity.HasIndex(e => new { e.GroupCode, e.Code })
                .HasFilter("tenant_id IS NULL AND org_id IS NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_item_group_code_system");

            entity.HasIndex(e => new { e.GroupCode, e.Code, e.TenantId })
                .HasFilter("org_id IS NULL AND tenant_id IS NOT NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_item_group_code_tenant");

            entity.HasIndex(e => new { e.GroupCode, e.Code, e.TenantId, e.OrgId })
                .HasFilter("org_id IS NOT NULL AND is_deleted = false")
                .IsUnique()
                .HasDatabaseName("ix_catalog_item_group_code_org");

            // Scope query index (SAD §3.2)
            entity.HasIndex(e => new { e.GroupCode, e.TenantId, e.OrgId })
                .HasDatabaseName("ix_catalog_item_scope");

            // Parent lookup indexes
            entity.HasIndex(e => e.ParentItemId)
                .HasDatabaseName("ix_catalog_item_parent_item");

            entity.HasIndex(e => e.ParentInGroupItemId)
                .HasDatabaseName("ix_catalog_item_parent_in_group");
        });
    }
}
