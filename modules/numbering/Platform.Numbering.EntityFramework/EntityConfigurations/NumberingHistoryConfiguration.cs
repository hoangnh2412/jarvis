using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.EntityFramework.EntityConfigurations;

public sealed class NumberingHistoryConfiguration : IEntityTypeConfiguration<NumberingHistoryEntity>
{
    public void Configure(EntityTypeBuilder<NumberingHistoryEntity> builder)
    {
        builder.ToTable("numbering_history", "numbering");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).UseIdentityAlwaysColumn();

        builder.Property(e => e.TemplateId).IsRequired();
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.OrgId).IsRequired();
        builder.Property(e => e.PeriodKey).HasMaxLength(32).IsRequired();
        builder.Property(e => e.PartitionKey).HasMaxLength(256).IsRequired();
        builder.Property(e => e.Counter).IsRequired();
        builder.Property(e => e.FormattedValue).HasMaxLength(500).IsRequired();
        builder.Property(e => e.GeneratedAt).IsRequired().HasColumnType("timestamp without time zone");
        builder.Property(e => e.ContextJson).IsRequired().HasDefaultValue("{}").HasColumnType("text");
        builder.Property(e => e.IsDeleted).IsRequired().HasDefaultValue(false);
        builder.Property(e => e.DeletedAt).HasColumnType("timestamp without time zone");

        builder.HasIndex(e => new { e.TemplateId, e.IsDeleted, e.GeneratedAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("IX_History_TemplateActive");

        builder.HasIndex(e => e.TenantId)
            .HasDatabaseName("IX_History_TenantId");

        builder.HasOne<NumberingTemplateEntity>()
            .WithMany()
            .HasForeignKey(e => e.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
