using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.OrgStructure.Api.Controllers;
using Platform.OrgStructure.Services;
using Platform.Orgs.Services;
using Platform.Tenants.Services;

namespace Platform.OrgStructure.Api.Extensions;

public static class OrgStructureApiExtensions
{
    /// <summary>Gắn controller <c>api/v1/org-structure</c>.</summary>
    public static IServiceCollection AddOrgStructureApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddControllers()
            .AddApplicationPart(typeof(OrgStructureController).Assembly);
        services.TryAddScoped<IOrgStructureWorkingScope, OrgStructureWorkingScopeService<TenantCatalogProfile, OrgCatalogOrgProfile>>();

        return services;
    }
}