using Microsoft.EntityFrameworkCore;
using Platform.Catalog.Contracts;

namespace Platform.Catalog;

/// <summary>
/// Core merge logic — implements <see cref="ICatalogReader"/> (SAD §5).
/// Queries all scope tiers and merges to produce the effective view.
/// </summary>
public sealed class CatalogMergeService : ICatalogReader
{
    private readonly ICatalogDbContext _db;

    public CatalogMergeService(ICatalogDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EffectiveCatalogItem>> ListEffectiveItemsAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);

        // Step 1: Query all items for the group across applicable scopes.
        var allItems = await QueryItemsByScopeAsync(groupCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        if (allItems.Count == 0)
            return [];

        // Step 2 + 3: Group by Code, highest priority wins, determine effectiveId.
        var byCode = allItems
            .GroupBy(i => i.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var effectiveItems = new List<EffectiveEntry>(byCode.Count);
        foreach (var group in byCode)
        {
            var sorted = group.OrderByDescending(i => ScopePriority(i)).ToList();
            var winner = sorted[0]; // highest priority

            // effectiveId = Id of the base (broadest scope) version
            var baseItem = sorted[^1]; // lowest priority = broadest scope
            var effectiveId = baseItem.Id;

            // Step 4a/4b: Resolve parent (winner's value or fall back to base)
            var parentItemId = winner.ParentItemId ?? baseItem.ParentItemId;
            var parentInGroupItemId = winner.ParentInGroupItemId ?? baseItem.ParentInGroupItemId;

            effectiveItems.Add(new EffectiveEntry(
                EffectiveId: effectiveId,
                GroupCode: winner.GroupCode,
                Code: winner.Code,
                Name: winner.Name,
                ParentItemId: parentItemId,
                ParentInGroupItemId: parentInGroupItemId,
                SortOrder: winner.SortOrder,
                IsActive: winner.IsActive,
                IsHidden: winner.IsHidden,
                IsSystem: baseItem.IsSystem,
                MetadataJson: winner.Metadata));
        }

        // Build an item Id → effective Id map for intra-group parent resolution
        var itemIdToEffectiveId = new Dictionary<Guid, Guid>();
        foreach (var group in byCode)
        {
            var sorted = group.OrderByDescending(i => ScopePriority(i)).ToList();
            var baseItem = sorted[^1];
            foreach (var item in sorted)
            {
                itemIdToEffectiveId[item.Id] = baseItem.Id;
            }
        }

        // Step 5: Filter — remove hidden items, keep inactive with flag.
        var result = new List<EffectiveCatalogItem>(effectiveItems.Count);
        foreach (var entry in effectiveItems)
        {
            if (entry.IsHidden)
                continue;

            // Resolve parentInGroupItemId: if it points to a raw item Id, map to its effective Id
            Guid? resolvedParentInGroup = null;
            if (entry.ParentInGroupItemId is Guid parentInGroupId)
            {
                resolvedParentInGroup = itemIdToEffectiveId.GetValueOrDefault(parentInGroupId, parentInGroupId);
            }

            result.Add(new EffectiveCatalogItem(
                Id: entry.EffectiveId,
                GroupCode: entry.GroupCode,
                Code: entry.Code,
                Name: entry.Name,
                ParentItemId: entry.ParentItemId,
                ParentInGroupItemId: resolvedParentInGroup,
                SortOrder: entry.SortOrder,
                IsActive: entry.IsActive,
                IsSystem: entry.IsSystem,
                MetadataJson: entry.MetadataJson));
        }

        return result
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Code, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<EffectiveCatalogItem?> GetEffectiveItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemCode);

        // Merge the full list, then pick the item by code.
        // This ensures the effective tree (parent resolution) is correct.
        var items = await ListEffectiveItemsAsync(groupCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        return items.FirstOrDefault(i =>
            string.Equals(i.Code, itemCode, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EffectiveCatalogGroup>> ListEffectiveGroupsAsync(
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        var allGroups = await QueryGroupsByScopeAsync(tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        if (allGroups.Count == 0)
            return [];

        var byCode = allGroups
            .GroupBy(g => g.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var result = new List<EffectiveCatalogGroup>(byCode.Count);
        foreach (var group in byCode)
        {
            var sorted = group.OrderByDescending(g => ScopePriority(g)).ToList();
            var winner = sorted[0];
            var baseGroup = sorted[^1];

            result.Add(new EffectiveCatalogGroup(
                Id: baseGroup.Id,
                Code: winner.Code,
                Name: winner.Name,
                ParentGroupCode: winner.ParentGroupCode ?? baseGroup.ParentGroupCode,
                SortOrder: winner.SortOrder,
                IsSystem: baseGroup.IsSystem,
                MetadataJson: winner.Metadata));
        }

        return result
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Code, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    // ───────────────────── Private helpers ─────────────────────

    private async Task<List<CatalogItemEntity>> QueryItemsByScopeAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        return await _db.CatalogItems
            .AsNoTracking()
            .Where(i =>
                i.GroupCode == groupCode
                && !i.IsDeleted
                && (
                    (i.TenantId == null && i.OrgId == null)                               // System
                    || (tenantId != null && i.TenantId == tenantId && i.OrgId == null)     // Tenant
                    || (tenantId != null && orgId != null && i.TenantId == tenantId && i.OrgId == orgId) // Org
                ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<List<CatalogGroupEntity>> QueryGroupsByScopeAsync(
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        return await _db.CatalogGroups
            .AsNoTracking()
            .Where(g =>
                !g.IsDeleted
                && (
                    (g.TenantId == null && g.OrgId == null)
                    || (tenantId != null && g.TenantId == tenantId && g.OrgId == null)
                    || (tenantId != null && orgId != null && g.TenantId == tenantId && g.OrgId == orgId)
                ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Scope priority: Org=3 > Tenant=2 > System=1.</summary>
    private static int ScopePriority(CatalogItemEntity item) =>
        item.OrgId is not null ? 3 :
        item.TenantId is not null ? 2 :
        1;

    /// <summary>Scope priority for groups.</summary>
    private static int ScopePriority(CatalogGroupEntity group) =>
        group.OrgId is not null ? 3 :
        group.TenantId is not null ? 2 :
        1;

    /// <summary>Internal intermediate representation before filtering.</summary>
    private sealed record EffectiveEntry(
        Guid EffectiveId,
        string GroupCode,
        string Code,
        string Name,
        Guid? ParentItemId,
        Guid? ParentInGroupItemId,
        int SortOrder,
        bool IsActive,
        bool IsHidden,
        bool IsSystem,
        string? MetadataJson);
}
