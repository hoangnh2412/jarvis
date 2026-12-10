using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.IdentityAdmin.Services;
using Platform.OrgStructure.Models;
using Platform.OrgStructure.Services;

namespace Platform.OrgStructure.EntityFramework.Services;

public sealed class OrgUserScopeService(
    RealmUserOperations realmUsers,
    IOrgStructureManager structure) : IOrgUserScopeService
{
    public async Task<OrgUserScopeResult> SetUserScopeAsync(
        Guid orgId,
        Guid userId,
        Guid? organizationalUnitId,
        CancellationToken cancellationToken = default)
    {
        var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.UserNotFound);

        OrganizationalUnitDescriptor? unit = null;
        if (organizationalUnitId is Guid unitId && unitId != Guid.Empty)
        {
            unit = await FindUnitInOrgAsync(orgId, unitId, cancellationToken).ConfigureAwait(false)
                ?? throw new NotFoundException(OrgStructureErrorCode.UnitNotFound);
        }

        var legalEntityId = unit?.BusinessProfileId?.ToString();
        await realmUsers.SyncOrgClaimsAsync(
                user,
                unit?.Id ?? Guid.Empty,
                unit?.UnitTypeCatalogItemId.ToString() ?? string.Empty,
                legalEntityId,
                unit?.Path ?? string.Empty,
                Guid.Empty,
                cancellationToken)
            .ConfigureAwait(false);

        return new OrgUserScopeResult(user.Id, user.OrganizationalUnitId, user.UnitType, legalEntityId, unit?.Path);
    }

    public async Task SyncMemberClaimsAsync(
        Guid orgId,
        Guid userId,
        Guid organizationalUnitId,
        Guid jobPositionId,
        CancellationToken cancellationToken = default)
    {
        var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null) return;

        var unit = await FindUnitInOrgAsync(orgId, organizationalUnitId, cancellationToken).ConfigureAwait(false);
        if (unit is null) return;

        await realmUsers.SyncOrgClaimsAsync(
                user,
                unit.Id,
                unit.UnitTypeCatalogItemId.ToString(),
                unit.BusinessProfileId?.ToString(),
                unit.Path,
                jobPositionId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<OrganizationalUnitDescriptor?> FindUnitInOrgAsync(
        Guid orgId,
        Guid unitId,
        CancellationToken cancellationToken)
    {
        var units = await structure.ListUnitsAsync(
            new ListOrganizationalUnitsQuery(orgId, null, null, null),
            cancellationToken).ConfigureAwait(false);
        return units.FirstOrDefault(item => item.Id == unitId);
    }
}
