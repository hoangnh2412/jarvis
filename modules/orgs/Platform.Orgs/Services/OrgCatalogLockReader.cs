using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Persistence;
using Platform.Tenants.Services;

namespace Platform.Orgs.Services;

/// <summary>
/// <see cref="ICatalogLockReader"/> đọc catalog tenant + org trên Master (ADR 2026-11-19 realm-scope-lock D4).
/// Tenant / org không có trong catalog ⇒ không khoá — caller đã kiểm tồn tại trước (đăng nhập, phạm vi request).
/// </summary>
public sealed class OrgCatalogLockReader<TOrg>(IOrgStore<TOrg> store, ITenantManager tenants) : ICatalogLockReader
    where TOrg : class, IOrgManagementEntity
{
    private readonly OrgLockEvaluator<TOrg> _locks = new(store, tenants);

    public async Task<CatalogLockState> GetAsync(
        Guid tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        var tenantLevel = await _locks.TenantLevelAsync(tenantId, cancellationToken).ConfigureAwait(false);
        if (orgId is not Guid id)
            return new CatalogLockState(tenantLevel, CatalogLockLevel.None);

        var org = await store.FindTrackedAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
        var orgLevel = org is null
            ? CatalogLockLevel.None
            : await _locks.OrgChainLevelAsync(org, cancellationToken).ConfigureAwait(false);
        return new CatalogLockState(tenantLevel, orgLevel);
    }
}
