using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Persistence;
using Platform.Tenants.Services;

namespace Platform.Orgs.Services;

/// <summary>
/// Mức khoá thật của org (ADR 2026-11-19 realm-scope-lock D4): mức cao nhất trên chuỗi tenant gốc … tenant, org gốc … org.
/// Một bản ghi: đi ngược chuỗi cha. Danh sách: dựng map một lần, không truy vấn lặp theo từng org.
/// </summary>
internal sealed class OrgLockEvaluator<TOrg>(IOrgStore<TOrg> store, ITenantManager tenants)
    where TOrg : class, IOrgManagementEntity
{
    /// <summary>Chặn vòng cha-con hỏng dữ liệu khi đi ngược chuỗi.</summary>
    private const int MaxDepth = 64;

    /// <summary>Mức thật của tenant (đã gộp chuỗi tenant cha). Tenant không có trong catalog ⇒ không khoá.</summary>
    public async Task<CatalogLockLevel> TenantLevelAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return tenant?.EffectiveLockLevel ?? CatalogLockLevel.None;
    }

    /// <summary>Mức cao nhất trên chuỗi org gốc … <paramref name="org"/> (chưa gộp tenant).</summary>
    public async Task<CatalogLockLevel> OrgChainLevelAsync(TOrg org, CancellationToken cancellationToken)
    {
        var level = org.LockLevel;
        var cursor = org.ParentId;
        var guard = 0;
        while (level != CatalogLockLevel.ReadWrite && cursor is Guid parentId && ++guard <= MaxDepth)
        {
            var parent = await store.FindTrackedAsync(org.TenantId, parentId, cancellationToken).ConfigureAwait(false);
            if (parent is null)
                break;

            level = CatalogLock.Max(level, parent.LockLevel);
            cursor = parent.ParentId;
        }

        return level;
    }

    public async Task<OrgDescriptor> DescribeAsync(TOrg org, CancellationToken cancellationToken)
    {
        var tenantLevel = await TenantLevelAsync(org.TenantId, cancellationToken).ConfigureAwait(false);
        var orgLevel = tenantLevel == CatalogLockLevel.ReadWrite
            ? CatalogLockLevel.ReadWrite
            : await OrgChainLevelAsync(org, cancellationToken).ConfigureAwait(false);
        return OrgDescriptorMapper.ToDescriptor(org, CatalogLock.Max(tenantLevel, orgLevel));
    }

    /// <summary>Org của một tenant, lọc tuỳ chọn; cha của org đã lọc lấy từ toàn bộ org tenant đó.</summary>
    public async Task<IReadOnlyList<OrgDescriptor>> ListAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken)
    {
        var rows = new List<TOrg>();
        var family = new List<TOrg>();
        var unfiltered = lockLevel is null && string.IsNullOrWhiteSpace(search);
        foreach (var tenantId in tenantIds)
        {
            var matched = await store.ListAsync(tenantId, lockLevel, search, cancellationToken).ConfigureAwait(false);
            if (matched.Count == 0)
                continue;

            rows.AddRange(matched);
            var all = unfiltered
                ? matched
                : await store.ListAsync(tenantId, null, null, cancellationToken).ConfigureAwait(false);
            family.AddRange(all);
        }

        return await DescribeManyAsync(rows, family, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Org mọi tenant (Platform) trong một truy vấn, lọc tuỳ chọn.</summary>
    public async Task<IReadOnlyList<OrgDescriptor>> ListCatalogAsync(
        Guid? tenantId,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken)
    {
        var rows = await store.ListAllAsync(tenantId, lockLevel, search, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0)
            return [];

        var unfiltered = lockLevel is null && string.IsNullOrWhiteSpace(search);
        var family = unfiltered
            ? rows
            : await store.ListAllAsync(tenantId, null, null, cancellationToken).ConfigureAwait(false);
        return await DescribeManyAsync(rows, family, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<OrgDescriptor>> DescribeManyAsync(
        IReadOnlyList<TOrg> rows,
        IReadOnlyList<TOrg> family,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0)
            return [];

        var tenantLevels = await TenantLevelsAsync(rows.Select(row => row.TenantId).Distinct().ToArray(), cancellationToken)
            .ConfigureAwait(false);
        var byId = new Dictionary<Guid, TOrg>();
        foreach (var org in family.Concat(rows))
            byId[org.Id] = org;

        return rows
            .Select(row =>
            {
                var tenantLevel = tenantLevels.GetValueOrDefault(row.TenantId, CatalogLockLevel.None);
                return OrgDescriptorMapper.ToDescriptor(row, CatalogLock.Max(tenantLevel, ChainLevel(row, byId)));
            })
            .ToArray();
    }

    /// <summary>Mức thật của các tenant: một tenant thì đi ngược chuỗi; nhiều tenant thì đọc catalog một lần.</summary>
    private async Task<IReadOnlyDictionary<Guid, CatalogLockLevel>> TenantLevelsAsync(
        IReadOnlyList<Guid> tenantIds,
        CancellationToken cancellationToken)
    {
        if (tenantIds.Count == 1)
        {
            var level = await TenantLevelAsync(tenantIds[0], cancellationToken).ConfigureAwait(false);
            return new Dictionary<Guid, CatalogLockLevel> { [tenantIds[0]] = level };
        }

        var all = await tenants.ListAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(tenant => tenant.Id, tenant => tenant.EffectiveLockLevel);
    }

    private static CatalogLockLevel ChainLevel(TOrg org, IReadOnlyDictionary<Guid, TOrg> byId)
    {
        var level = org.LockLevel;
        var cursor = org.ParentId;
        var guard = 0;
        while (level != CatalogLockLevel.ReadWrite
            && cursor is Guid parentId
            && ++guard <= MaxDepth
            && byId.TryGetValue(parentId, out var parent))
        {
            level = CatalogLock.Max(level, parent.LockLevel);
            cursor = parent.ParentId;
        }

        return level;
    }
}
