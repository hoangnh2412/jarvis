using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Platform.OrgStructure.Services;

namespace Platform.OrgStructure.Extensions;

public static class PlatformOrgStructureExtensions
{
    public static PlatformOrgStructureBuilder<TUnit, TLegalEntity> AddPlatformOrgStructure<
        TUnit, TLegalEntity>(this IHostApplicationBuilder builder)
        where TUnit : class, IOrganizationalUnitEntity
        where TLegalEntity : class, ILegalEntityEntity
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.Configure<OrgStructureOptions>(builder.Configuration.GetSection(OrgStructureOptions.SectionName));
        builder.Services.AddHttpContextAccessor();
        builder.Services.TryAddScoped<IOrgStructureManager, OrgStructureManager<TUnit, TLegalEntity>>();
        builder.Services.TryAddScoped<IRequestOrgUnitScope, RequestOrgUnitScopeService>();
        return new PlatformOrgStructureBuilder<TUnit, TLegalEntity>(builder);
    }
}
