using Microsoft.EntityFrameworkCore;
using Platform.Numbering.EntityFramework.EntityConfigurations;

namespace Platform.Numbering.EntityFramework.Extensions;

/// <summary>Extension cho DbContext host — gọi trong OnModelCreating.</summary>
public static class NumberingModelBuilderExtensions
{
    public static ModelBuilder ApplyPlatformNumbering(this ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new NumberingTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new NumberingSequenceConfiguration());
        modelBuilder.ApplyConfiguration(new NumberingHistoryConfiguration());
        return modelBuilder;
    }
}
