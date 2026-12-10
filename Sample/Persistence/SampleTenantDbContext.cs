using Microsoft.EntityFrameworkCore;
using Platform.Host.Postgresql.Persistence;
using Platform.Modules.BusinessProfile.EntityFramework;
using Platform.Numbering.EntityFramework.Extensions;
using Platform.Numbering.Persistence;
using Sample.AuthorizationDemo;
using Sample.Entities;

namespace Sample.Persistence;

public class SampleTenantDbContext(
    DbContextOptions<SampleTenantDbContext> options)
    : PlatformTenantDbContext(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<BasicAuthUser> BasicAuthUsers => Set<BasicAuthUser>();
    public DbSet<ApiKeyCredential> ApiKeyCredentials => Set<ApiKeyCredential>();
    public DbSet<TenantPasswordPolicy> TenantPasswordPolicies => Set<TenantPasswordPolicy>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<SampleExcelTemplate> ExcelTemplates => Set<SampleExcelTemplate>();

    public DbSet<SampleExpenseRow> Expenses => Set<SampleExpenseRow>();

    // Numbering
    public DbSet<NumberingTemplateEntity> NumberingTemplates => Set<NumberingTemplateEntity>();
    public DbSet<NumberingSequenceEntity> NumberingSequences => Set<NumberingSequenceEntity>();
    public DbSet<NumberingHistoryEntity> NumberingHistory => Set<NumberingHistoryEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new StudentEntityConfiguration());
        modelBuilder.ApplyConfiguration(new BasicAuthUserEntityConfiguration());
        modelBuilder.ApplyConfiguration(new ApiKeyCredentialEntityConfiguration());
        modelBuilder.ApplyConfiguration(new TenantPasswordPolicyEntityConfiguration());
        modelBuilder.ApplyConfiguration(new SampleExcelTemplateEntityConfiguration());
        modelBuilder.ApplyBusinessProfileModel("public");
        modelBuilder.Entity<Department>().ToTable("departments");
        modelBuilder.Entity<Employee>().ToTable("employees");
        modelBuilder.Entity<Position>().ToTable("positions");

        modelBuilder.ApplyPlatformNumbering();

        modelBuilder.Entity<SampleExpenseRow>(entity =>
        {
            entity.ToTable("sample_expenses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Code).HasMaxLength(32);
            entity.Property(e => e.Amount).HasPrecision(18, 2);
        });
    }
}
