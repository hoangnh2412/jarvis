using Microsoft.Extensions.Hosting;

namespace Platform.OrgStructure.Extensions;

public sealed class PlatformOrgStructureBuilder<TUnit, TLegalEntity>
    where TUnit : class, IOrganizationalUnitEntity
    where TLegalEntity : class, ILegalEntityEntity
{
    internal PlatformOrgStructureBuilder(IHostApplicationBuilder hostBuilder)
    {
        HostBuilder = hostBuilder;
    }

    public IHostApplicationBuilder HostBuilder { get; }
}
