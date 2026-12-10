using Microsoft.EntityFrameworkCore;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Catalog;

/// <summary>
/// Validates no cycles when setting parent (intra-group: parentInGroupItemId).
/// Walks the ancestor chain in the effective tree; if the item being modified
/// is reached, throws <see cref="BadRequestException"/> with <see cref="CatalogErrorCode.CycleDetected"/>.
/// MaxDepth guard = 64 (same pattern as TenantManager.EnsureParentAsync — CAT-BR-022).
/// </summary>
public sealed class CycleValidator
{
    /// <summary>Maximum ancestor depth before treating as a cycle.</summary>
    private const int MaxDepth = 64;

    private readonly ICatalogDbContext _db;

    public CycleValidator(ICatalogDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    /// <summary>
    /// Ensure setting <paramref name="proposedParentId"/> as the intra-group parent
    /// of <paramref name="itemId"/> does not create a cycle.
    /// Works on raw DB items (all scopes for the group), considering overrides.
    /// </summary>
    public async Task EnsureNoCycleAsync(
        Guid itemId,
        Guid? proposedParentId,
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        if (proposedParentId is null)
            return;

        if (proposedParentId == itemId)
            throw new BadRequestException(CatalogErrorCode.CycleDetected);

        // Load all items in the group for the applicable scopes (non-deleted).
        var allItems = await _db.CatalogItems
            .AsNoTracking()
            .Where(i =>
                i.GroupCode == groupCode
                && !i.IsDeleted
                && (
                    (i.TenantId == null && i.OrgId == null)
                    || (tenantId != null && i.TenantId == tenantId && i.OrgId == null)
                    || (tenantId != null && orgId != null && i.TenantId == tenantId && i.OrgId == orgId)
                ))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Build Id → code map and code → effective node for traversal
        var idToCode = new Dictionary<Guid, string>();
        foreach (var item in allItems)
        {
            idToCode.TryAdd(item.Id, item.Code);
        }

        var byCode = allItems
            .GroupBy(i => i.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var sorted = g.OrderByDescending(i => ScopePriority(i)).ToList();
                    var winner = sorted[0];
                    var baseItem = sorted[^1];
                    return winner.ParentInGroupItemId ?? baseItem.ParentInGroupItemId;
                },
                StringComparer.OrdinalIgnoreCase);

        // Walk from the proposed parent upwards
        var cursor = proposedParentId;
        var guard = 0;
        while (cursor is Guid currentId)
        {
            if (currentId == itemId || ++guard > MaxDepth)
                throw new BadRequestException(CatalogErrorCode.CycleDetected);

            if (!idToCode.TryGetValue(currentId, out var code))
                break; // parent not found in scope — no cycle risk

            if (!byCode.TryGetValue(code, out var parentInGroupId))
                break;

            cursor = parentInGroupId;
        }
    }

    private static int ScopePriority(CatalogItemEntity item) =>
        item.OrgId is not null ? 3 :
        item.TenantId is not null ? 2 :
        1;
}
