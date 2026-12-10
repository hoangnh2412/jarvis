using Platform.Catalog;
using Platform.Catalog.Api;
using Platform.Catalog.EntityFramework;
using Sample.Persistence;

namespace Sample.Extensions;

/// <summary>
/// Registers Catalog module services on the Master DbContext.
/// Catalog data (groups, items) is scope-aware (System/Tenant/Org) and lives on the Master DB.
/// </summary>
public static class SampleCatalogExtensions
{
    public static WebApplicationBuilder AddSampleCatalog(this WebApplicationBuilder builder)
    {
        // Domain services: ICatalogReader (cached), ICatalogWriter, guards
        builder.Services.AddCatalogServices();

        // EF layer: TDbContext constraint check (placeholder — later steps add repositories)
        builder.Services.AddCatalogEntityFramework<SampleMasterDbContext>();

        // ICatalogDbContext → SampleMasterDbContext (domain services query via this interface)
        builder.Services.AddScoped<ICatalogDbContext>(sp =>
            sp.GetRequiredService<SampleMasterDbContext>());

        // HTTP API: controller assembly discovery
        builder.Services.AddCatalogApi();

        return builder;
    }
}