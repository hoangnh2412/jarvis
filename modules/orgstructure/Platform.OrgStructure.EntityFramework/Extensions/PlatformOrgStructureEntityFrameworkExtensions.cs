using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.DDD.Domain.Repositories;
using Platform.OrgStructure;
using Platform.OrgStructure.EntityFramework.Persistence;
using Platform.OrgStructure.Extensions;
using Platform.OrgStructure.Persistence;

namespace Platform.OrgStructure.EntityFramework.Extensions;

public static class PlatformOrgStructureEntityFrameworkExtensions
{
    public static PlatformOrgStructureBuilder<TUnit, TLegalEntity> UseEntityFramework<
        TUnit, TLegalEntity, TUnitOfWork>(
        this PlatformOrgStructureBuilder<TUnit, TLegalEntity> builder)
        where TUnit : class, IOrganizationalUnitEntity
        where TLegalEntity : class, ILegalEntityEntity
        where TUnitOfWork : class, IUnitOfWork
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HostBuilder.Services.TryAddScoped<
            IOrgStructureStore<TUnit, TLegalEntity>,
            OrgStructureStore<TUnit, TLegalEntity, TUnitOfWork>>();
        return builder;
    }
}
