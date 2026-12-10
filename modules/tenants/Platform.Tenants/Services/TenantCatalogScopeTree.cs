using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Tenants.Services;

/// <summary>Cây tenant cho phạm vi request (ADR 2026-11-19 realm-scope-lock D2 TH2) — đọc catalog trên Master.</summary>
public sealed class TenantCatalogScopeTree(ITenantManager tenants) : ITenantScopeTree
{
    public async Task<bool> IsSameOrDescendantAsync(
        Guid rootTenantId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        if (rootTenantId == tenantId)
            return true;

        try
        {
            var subtree = await tenants.ListSubtreeAsync(rootTenantId, cancellationToken).ConfigureAwait(false);
            return subtree.Any(tenant => tenant.Id == tenantId);
        }
        catch (NotFoundException)
        {
            return false;
        }
    }
}
