using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.OrgStructure.Services;

public sealed class OrgStructureWorkingScopeService<TTenant, TOrg>(
    ICurrentTenant<TTenant> currentTenant,
    ICurrentOrg<TOrg> currentOrg) : IOrgStructureWorkingScope
    where TTenant : class, ICurrentTenantIdentity
    where TOrg : class, ICurrentOrgIdentity
{
    public async Task<OrgStructureWorkingScope> RequireAsync(CancellationToken cancellationToken = default) =>
        await FindAsync(cancellationToken).ConfigureAwait(false)
        ?? throw new ForbiddenException(OrgStructureErrorCode.WorkingScopeMissing);

    public async Task<OrgStructureWorkingScope?> FindAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = await currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        var orgId = await currentOrg.GetIdAsync(cancellationToken).ConfigureAwait(false);
        var hasTenant = tenantId is Guid tenant && tenant != Guid.Empty;
        var hasOrg = orgId is Guid org && org != Guid.Empty;
        if (!hasTenant || !hasOrg)
            return null;

        return new OrgStructureWorkingScope(tenantId!.Value, orgId!.Value);
    }
}
