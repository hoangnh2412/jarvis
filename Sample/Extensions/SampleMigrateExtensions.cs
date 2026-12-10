using Elsa.Persistence.EFCore.Modules.Management;
using Elsa.Persistence.EFCore.Modules.Runtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Authorization.Services;
using Platform.Host.Postgresql.Extensions;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.ORM.EntityFramework;
using Platform.Workflow.Configuration;
using Sample.Authentication;
using Sample.AuthorizationDemo;
using Sample.Persistence;

namespace Sample.Extensions;

public static class SampleMigrateExtensions
{
    public static async Task MigrateAndSeedAsync(this WebApplication app)
    {
        app.EnsureMigrateDb<ISampleMasterUnitOfWork>();
        app.EnsureMigrateTemplateDb<SampleTenantDbContext>((config, options) => options.UsePlatformHostPostgreSql(config.GetConnectionString(SampleDbContextExtensions.TenantConnectionStringName)));

        var workflowEnabled = app.Configuration.GetValue("Elsa:Enabled", true);
        var workflowOptions = ElsaWorkflowOptions.FromConfiguration(app.Configuration);
        if (workflowEnabled && workflowOptions.Mode == WorkflowExecutionMode.Embedded)
        {
            var elsaConnectionString = app.Configuration.GetConnectionString(workflowOptions.ConnectionStringName);
            if (string.IsNullOrWhiteSpace(elsaConnectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{workflowOptions.ConnectionStringName}' is not configured or empty.");
            }

            app.EnsureMigrateTemplateDb<ManagementElsaDbContext>((_, options) => options.UseNpgsql(elsaConnectionString));
            app.EnsureMigrateTemplateDb<RuntimeElsaDbContext>((_, options) => options.UseNpgsql(elsaConnectionString));
        }

        await app.SeedSampleMasterAuthorizationAsync();
        await app.SeedSampleAuthorizationAsync();
        // await SampleLoginScopeSeed.EnsureAsync(app);
    }

        /// <summary>
    /// DEC-ARC-007: seed data chính qua migration SQL (idempotent INSERT ... ON CONFLICT DO NOTHING).
    /// Runtime seed là fallback cho product contributions. EnsureAdminPermissionWildcardAsync đã nằm trong migration SQL.
    /// </summary>
    private static async Task SeedSampleMasterAuthorizationAsync(this WebApplication app, CancellationToken cancellationToken = default)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        try
        {
            var master = services.GetRequiredService<SampleMasterDbContext>();

            // Migration SQL — 3 roles, 8 policies, rules, ADMIN wildcard (idempotent)
            await master.ApplySeedMigrationAsync(cancellationToken).ConfigureAwait(false);

            // Runtime seed fallback — product contributions (Sample demo roles/policies)
            var validator = services.GetRequiredService<OperandValidator>();
            var catalog = services.GetRequiredService<AuthorizationDataSeeder>().BuildCatalog();
            await master.SeedAsync(catalog, validator, cancellationToken).ConfigureAwait(false);

            // Bootstrap admin + platform claims (giữ nguyên — DEC-ARC-007)
            var aligner = services.GetRequiredService<SystemAuthorizationAligner>();
            await aligner.AlignAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "Bỏ qua seed phân quyền Master: không chuẩn bị được database Master.");
        }
    }
}
