namespace Platform.Authorization.EntityFramework.Persistence.EntityConfigurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Authentication.Identity.Domain;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("AspNetRoles", "identity");
        builder.Property(r => r.RoleLevel).HasDefaultValue(100);
        builder.Property(r => r.IsSystemRole).HasDefaultValue(false);
        builder.Property(r => r.DisplayName).HasMaxLength(255);
        builder.Property(r => r.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // F14: TenantId/OrgId columns (BR-032).
        builder.Property(r => r.TenantId);
        builder.Property(r => r.OrgId);
        builder.HasIndex(r => r.RoleLevel);
        // F14: composite index for scope-based role queries.
        builder.HasIndex(r => new { r.TenantId, r.OrgId });
    }
}
