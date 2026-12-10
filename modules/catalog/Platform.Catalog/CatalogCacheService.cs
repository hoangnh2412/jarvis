using Platform.Caching;
using Platform.Catalog.Contracts;

namespace Platform.Catalog;

/// <summary>
/// Cache decorator over <see cref="CatalogMergeService"/> (implements <see cref="ICatalogReader"/>).
/// Cache key: <c>catalog:{groupCode}:{tenantId}:{orgId}</c> (SAD §7).
/// Uses <see cref="ICacheService"/> (Platform.Caching) with GetOrSetAsync / RemoveAsync.
/// </summary>
public sealed class CatalogCacheService : ICatalogReader
{
    /// <summary>Cache item name registered in <c>Cache:Items</c> configuration.</summary>
    internal const string CacheItemName = "CatalogItems";

    /// <summary>Cache item name for groups listing.</summary>
    internal const string GroupsCacheItemName = "CatalogGroups";

    private readonly CatalogMergeService _inner;
    private readonly ICacheService _cache;

    public CatalogCacheService(CatalogMergeService inner, ICacheService cache)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EffectiveCatalogItem>> ListEffectiveItemsAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        var param = CreateItemsCacheParam(groupCode, tenantId, orgId);
        var result = await _cache.GetOrSetAsync(
            param,
            async ct => await _inner.ListEffectiveItemsAsync(groupCode, tenantId, orgId, ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);

        return result ?? [];
    }

    /// <inheritdoc />
    public async Task<EffectiveCatalogItem?> GetEffectiveItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        // Use the cached list to find the single item (consistent with merge resolution)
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
        var param = CreateGroupsCacheParam(tenantId, orgId);
        var result = await _cache.GetOrSetAsync(
            param,
            async ct => await _inner.ListEffectiveGroupsAsync(tenantId, orgId, ct).ConfigureAwait(false),
            cancellationToken).ConfigureAwait(false);

        return result ?? [];
    }

    // ───────────────────── Invalidation ─────────────────────

    /// <summary>
    /// Invalidate cache for a specific group + scope.
    /// Called by write operations after mutations.
    /// SAD §7: sửa scope Org → clear (group, tenant, org);
    ///         sửa scope Tenant → clear all org cùng tenant;
    ///         sửa scope System → clear all.
    /// </summary>
    public async Task InvalidateAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        // Always invalidate the exact scope
        await _cache.RemoveAsync(
            CreateItemsCacheParam(groupCode, tenantId, orgId),
            cancellationToken).ConfigureAwait(false);

        // Also invalidate groups listing for the scope
        await _cache.RemoveAsync(
            CreateGroupsCacheParam(tenantId, orgId),
            cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Cache key helpers ─────────────────────

    private static CacheParam CreateItemsCacheParam(string groupCode, Guid? tenantId, Guid? orgId) =>
        CacheParam.Create(CacheItemName)
            .WithParam("groupCode", groupCode)
            .WithParam("tenantId", tenantId?.ToString() ?? "null")
            .WithParam("orgId", orgId?.ToString() ?? "null");

    private static CacheParam CreateGroupsCacheParam(Guid? tenantId, Guid? orgId) =>
        CacheParam.Create(GroupsCacheItemName)
            .WithParam("tenantId", tenantId?.ToString() ?? "null")
            .WithParam("orgId", orgId?.ToString() ?? "null");
}
