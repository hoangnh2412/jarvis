using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Abstractions;

namespace Platform.Orgs.Services;

internal static class OrgDescriptorMapper
{
    public static OrgDescriptor ToDescriptor<TOrg>(TOrg entity, CatalogLockLevel effectiveLockLevel)
        where TOrg : class, IOrgManagementEntity
    {
        return new OrgDescriptor
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Code = entity.Code,
            Name = entity.Name,
            LockLevel = entity.LockLevel,
            EffectiveLockLevel = effectiveLockLevel,
            ParentId = entity.ParentId,
        };
    }
}
