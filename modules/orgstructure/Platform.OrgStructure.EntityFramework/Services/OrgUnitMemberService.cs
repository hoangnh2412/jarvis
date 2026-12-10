using Microsoft.EntityFrameworkCore;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.IdentityAdmin.Services;
using Platform.OrgStructure.EntityFramework.Persistence;
using Platform.OrgStructure.Services;

namespace Platform.OrgStructure.EntityFramework.Services;

/// <summary>
/// Thành viên đơn vị: CRUD + đồng bộ claim phạm vi tổ chức của user qua <see cref="RealmUserOperations"/>.
/// Catalog references (JobPositionId, JobGradeId, JobTitleId) trỏ đến CatalogItem trong module CAT;
/// validation reference nằm ở CAT, không ở đây.
/// </summary>
public sealed class OrgUnitMemberService<TMember, TUnit>(
    IOrgStructureDbContextProvider dbProvider,
    RealmUserOperations realmUsers) : IOrgUnitMemberService
    where TMember : class, IOrgUnitMemberEntity
    where TUnit : class, IOrganizationalUnitEntity
{
    public async Task<IReadOnlyList<OrgUnitMemberCount>> CountByOrgAsync(
        Guid orgId,
        CancellationToken cancellationToken)
    {
        var db = dbProvider.DbContext;
        return await db.Set<TMember>()
            .AsNoTracking()
            .Where(x => x.OrgId == orgId)
            .GroupBy(x => x.OrganizationalUnitId)
            .Select(g => new OrgUnitMemberCount(
                g.Key,
                g.Count(x => x.IsActive),
                g.Count()))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OrgUnitMemberDto>> ListByUnitAsync(
        Guid orgId,
        Guid organizationalUnitId,
        CancellationToken cancellationToken)
    {
        var db = dbProvider.DbContext;
        await EnsureUnitInOrgAsync(db, orgId, organizationalUnitId, cancellationToken).ConfigureAwait(false);

        var rows = await db.Set<TMember>()
            .AsNoTracking()
            .Where(x => x.OrgId == orgId && x.OrganizationalUnitId == organizationalUnitId)
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (rows.Count == 0)
            return [];

        // Catalog names resolved by consumer via ICatalogReader; DTO carries Ids.
        var result = new List<OrgUnitMemberDto>(rows.Count);
        foreach (var row in rows)
        {
            var user = await realmUsers.FindByIdAsync(row.UserId, cancellationToken).ConfigureAwait(false);
            string? displayName = user is null
                ? null
                : await realmUsers.GetDisplayNameAsync(user, cancellationToken).ConfigureAwait(false);

            result.Add(new OrgUnitMemberDto(
                row.Id,
                row.UserId,
                user?.UserName ?? row.UserId.ToString(),
                displayName,
                row.JobPositionId,
                string.Empty,
                string.Empty,
                row.JobGradeId,
                string.Empty,
                string.Empty,
                row.JobTitleId,
                null,
                null,
                row.IsActive,
                row.OrganizationalUnitId));
        }

        return result;
    }

    public async Task<OrgUnitMemberDto> CreateAsync(
        Guid orgId,
        Guid organizationalUnitId,
        OrgUnitMemberCreateInput input,
        CancellationToken cancellationToken)
    {
        var missingInput = input.UserId == Guid.Empty || input.JobPositionId == Guid.Empty || input.JobGradeId == Guid.Empty;
        if (missingInput)
            throw new BadRequestException(OrgStructureErrorCode.MemberInputRequired);

        var db = dbProvider.DbContext;
        await EnsureUnitInOrgAsync(db, orgId, organizationalUnitId, cancellationToken).ConfigureAwait(false);

        _ = await realmUsers.FindByIdAsync(input.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.UserNotFound);

        var duplicate = await db.Set<TMember>().AnyAsync(
            x => x.OrganizationalUnitId == organizationalUnitId && x.UserId == input.UserId,
            cancellationToken).ConfigureAwait(false);
        if (duplicate)
            throw new ConflictException(OrgStructureErrorCode.MemberAlreadyExists);

        var entity = Activator.CreateInstance<TMember>();
        entity.Id = Guid.NewGuid();
        entity.OrgId = orgId;
        entity.OrganizationalUnitId = organizationalUnitId;
        entity.UserId = input.UserId;
        entity.JobPositionId = input.JobPositionId;
        entity.JobGradeId = input.JobGradeId;
        entity.JobTitleId = input.JobTitleId;
        entity.IsActive = true;
        db.Set<TMember>().Add(entity);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await SyncClaimsAsync(db, entity, cancellationToken).ConfigureAwait(false);
        var list = await ListByUnitAsync(orgId, organizationalUnitId, cancellationToken).ConfigureAwait(false);
        return list.First(x => x.Id == entity.Id);
    }

    public async Task<OrgUnitMemberDto> UpdateAsync(Guid id, OrgUnitMemberUpdateInput input, CancellationToken cancellationToken)
    {
        var missingJob = input.JobPositionId == Guid.Empty || input.JobGradeId == Guid.Empty;
        if (missingJob)
            throw new BadRequestException(OrgStructureErrorCode.MemberJobRequired);

        var db = dbProvider.DbContext;
        var entity = await db.Set<TMember>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.MemberNotFound);

        entity.JobPositionId = input.JobPositionId;
        entity.JobGradeId = input.JobGradeId;
        entity.JobTitleId = input.JobTitleId;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await SyncClaimsAsync(db, entity, cancellationToken).ConfigureAwait(false);

        var list = await ListByUnitAsync(entity.OrgId, entity.OrganizationalUnitId, cancellationToken)
            .ConfigureAwait(false);
        return list.First(x => x.Id == id);
    }

    public async Task<OrgUnitMemberDto> SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var db = dbProvider.DbContext;
        var entity = await db.Set<TMember>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.MemberNotFound);
        entity.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        if (isActive)
            await SyncClaimsAsync(db, entity, cancellationToken).ConfigureAwait(false);
        else
            await ResyncOrClearClaimsAsync(db, entity.UserId, cancellationToken).ConfigureAwait(false);

        var list = await ListByUnitAsync(entity.OrgId, entity.OrganizationalUnitId, cancellationToken)
            .ConfigureAwait(false);
        return list.First(x => x.Id == id);
    }

    private async Task SyncClaimsAsync(DbContext db, TMember member, CancellationToken cancellationToken)
    {
        var unit = await db.Set<TUnit>()
            .AsNoTracking()
            .FirstAsync(x => x.Id == member.OrganizationalUnitId, cancellationToken)
            .ConfigureAwait(false);
        var user = await realmUsers.FindByIdAsync(member.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.UserNotFound);
        await realmUsers.SyncOrgClaimsAsync(
                user,
                unit.Id,
                unit.UnitTypeCatalogItemId.ToString(),
                unit.BusinessProfileId?.ToString(),
                unit.Path,
                member.JobPositionId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task ResyncOrClearClaimsAsync(DbContext db, Guid userId, CancellationToken cancellationToken)
    {
        var next = await db.Set<TMember>()
            .AsNoTracking()
            .Where(row => row.UserId == userId && row.IsActive)
            .OrderByDescending(row => row.Id)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        var user = await realmUsers.FindByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(OrgStructureErrorCode.UserNotFound);
        if (next is null)
        {
            await realmUsers.ClearOrgScopeAsync(user, cancellationToken).ConfigureAwait(false);
            return;
        }

        await SyncClaimsAsync(db, next, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureUnitInOrgAsync(DbContext db, Guid orgId, Guid unitId, CancellationToken cancellationToken)
    {
        var exists = await db.Set<TUnit>().AnyAsync(
            x => x.Id == unitId && x.OrgId == orgId,
            cancellationToken).ConfigureAwait(false);
        if (!exists)
            throw new NotFoundException(OrgStructureErrorCode.UnitNotFound);
    }
}