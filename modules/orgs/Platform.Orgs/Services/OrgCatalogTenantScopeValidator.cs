using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Persistence;

namespace Platform.Orgs.Services;

/// <summary>
/// Org phải tồn tại trong tenant (phạm vi request TH2/TH4 — ADR 2026-11-19 realm-scope-lock D2).
/// Không kiểm khoá: resolver tra khoá sau, qua <see cref="ICatalogLockReader"/>.
/// </summary>
public sealed class OrgCatalogTenantScopeValidator<TOrg>(IOrgStore<TOrg> store) : IOrgTenantScopeValidator
    where TOrg : class, IOrgManagementEntity
{
    public async Task ValidateOrgBelongsToTenantAsync(
        Guid orgId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var entity = await store.FindTrackedAsync(tenantId, orgId, cancellationToken).ConfigureAwait(false);
        if (entity is null)
            throw new NotFoundException(OrgErrorCode.NotFound);
    }
}
