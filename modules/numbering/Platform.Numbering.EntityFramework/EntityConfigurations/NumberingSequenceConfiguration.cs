using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.EntityFramework.EntityConfigurations;

public sealed class NumberingSequenceConfiguration : IEntityTypeConfiguration<NumberingSequenceEntity>
{
    public void Configure(EntityTypeBuilder<NumberingSequenceEntity> builder)
    {
        builder.ToTable("numbering_sequences", "numbering");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.TemplateId).IsRequired();
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.OrgId).IsRequired();
        builder.Property(e => e.PeriodKey).HasMaxLength(32).IsRequired().HasDefaultValue("");
        builder.Property(e => e.PartitionKey).HasMaxLength(256).IsRequired().HasDefaultValue("");
        builder.Property(e => e.Counter).IsRequired().HasDefaultValue(0L);
        builder.Property(e => e.State).IsRequired().HasDefaultValue("{}").HasColumnType("text");
        builder.Property(e => e.LastGeneratedAt).HasColumnType("timestamp without time zone");

        builder.HasIndex(e => new { e.TemplateId, e.PeriodKey, e.PartitionKey })
            .IsUnique()
            .HasDatabaseName("UQ_Sequence_Identity");

        builder.HasIndex(e => e.TenantId)
            .HasDatabaseName("IX_Sequence_TenantId");

        builder.HasOne<NumberingTemplateEntity>()
            .WithMany()
            .HasForeignKey(e => e.TemplateId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
