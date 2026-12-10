using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.EntityFramework.EntityConfigurations;

public sealed class NumberingTemplateConfiguration : IEntityTypeConfiguration<NumberingTemplateEntity>
{
    public void Configure(EntityTypeBuilder<NumberingTemplateEntity> builder)
    {
        builder.ToTable("numbering_templates", "numbering");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.OrgId).IsRequired();
        builder.Property(e => e.Key).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Format).HasMaxLength(500).IsRequired();
        builder.Property(e => e.ResetCycle).IsRequired();
        builder.Property(e => e.Step).IsRequired().HasDefaultValue(1);
        builder.Property(e => e.HistoryEnabled).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.Property(e => e.IsActive).IsRequired().HasDefaultValue(true);
        builder.Property(e => e.CreatedAt).IsRequired().HasColumnType("timestamp without time zone");

        builder.HasIndex(e => new { e.TenantId, e.OrgId, e.Key })
            .IsUnique()
            .HasDatabaseName("UQ_Template_TenantOrgKey");

        builder.HasIndex(e => e.TenantId)
            .HasDatabaseName("IX_Template_TenantId");
    }
}
