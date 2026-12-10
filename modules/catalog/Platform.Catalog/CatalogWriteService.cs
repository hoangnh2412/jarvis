using Microsoft.EntityFrameworkCore;
using Platform.Catalog.Contracts;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Catalog;

/// <summary>
/// CRUD + override + revert + hide + deactivate operations for catalog groups and items.
/// Implements <see cref="ICatalogWriter"/>.
/// </summary>
public sealed class CatalogWriteService : ICatalogWriter
{
    private readonly ICatalogDbContext _db;
    private readonly CycleValidator _cycleValidator;
    private readonly CatalogUsageGuard _usageGuard;
    private readonly CatalogCacheService? _cache;

    public CatalogWriteService(
        ICatalogDbContext db,
        CycleValidator cycleValidator,
        CatalogUsageGuard usageGuard,
        CatalogCacheService? cache = null)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _cycleValidator = cycleValidator ?? throw new ArgumentNullException(nameof(cycleValidator));
        _usageGuard = usageGuard ?? throw new ArgumentNullException(nameof(usageGuard));
        _cache = cache;
    }

    // ───────────────────── Group ─────────────────────

    /// <inheritdoc />
    public async Task<CatalogGroupEntity> CreateGroupAsync(
        CreateCatalogGroupInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Name);

        // Validate unique (Code, TenantId, OrgId)
        var exists = await _db.CatalogGroups
            .AnyAsync(g =>
                g.Code == input.Code
                && g.TenantId == input.TenantId
                && g.OrgId == input.OrgId
                && !g.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        if (exists)
            throw new ConflictException(CatalogErrorCode.GroupCodeAlreadyExists);

        // Validate parentGroupCode — 1 level max (CAT-BR-019): parent group itself must not have a parent
        if (!string.IsNullOrWhiteSpace(input.ParentGroupCode))
        {
            var parentGroup = await FindGroupByCodeAsync(input.ParentGroupCode, input.TenantId, input.OrgId, cancellationToken)
                .ConfigureAwait(false);
            if (parentGroup is null)
                throw new NotFoundException(CatalogErrorCode.ParentGroupNotFound);

            if (!string.IsNullOrWhiteSpace(parentGroup.ParentGroupCode))
                throw new BadRequestException(CatalogErrorCode.InvalidInput);
        }

        var entity = new CatalogGroupEntity
        {
            Id = Guid.NewGuid(),
            Code = input.Code,
            Name = input.Name,
            TenantId = input.TenantId,
            OrgId = input.OrgId,
            ParentGroupCode = input.ParentGroupCode,
            SortOrder = input.SortOrder,
            Metadata = input.Metadata,
            CreatedAt = DateTime.UtcNow,
        };

        _db.CatalogGroups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(input.Code, input.TenantId, input.OrgId, cancellationToken).ConfigureAwait(false);
        return entity;
    }

    /// <inheritdoc />
    public async Task<CatalogGroupEntity> UpdateGroupAsync(
        UpdateCatalogGroupInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Name);

        var entity = await FindGroupRequiredAsync(input.Code, input.TenantId, input.OrgId, cancellationToken)
            .ConfigureAwait(false);

        // name, sortOrder, metadata only — code is immutable (CAT-BR-026)
        entity.Name = input.Name;
        entity.SortOrder = input.SortOrder;
        entity.Metadata = input.Metadata;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(input.Code, input.TenantId, input.OrgId, cancellationToken).ConfigureAwait(false);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteGroupAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);

        var entity = await FindGroupRequiredAsync(groupCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        if (entity.IsSystem)
            throw new ConflictException(CatalogErrorCode.CannotDeleteSystemGroup);

        // Check has items
        var hasItems = await _db.CatalogItems
            .AnyAsync(i =>
                i.GroupCode == groupCode
                && i.TenantId == tenantId
                && i.OrgId == orgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        if (hasItems)
            throw new ConflictException(CatalogErrorCode.GroupHasItems);

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Item CRUD ─────────────────────

    /// <inheritdoc />
    public async Task<CatalogItemEntity> CreateItemAsync(
        CreateCatalogItemInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.GroupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Name);

        // Validate unique (GroupCode, Code, TenantId, OrgId)
        var exists = await _db.CatalogItems
            .AnyAsync(i =>
                i.GroupCode == input.GroupCode
                && i.Code == input.Code
                && i.TenantId == input.TenantId
                && i.OrgId == input.OrgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        if (exists)
            throw new ConflictException(CatalogErrorCode.ItemCodeAlreadyExists);

        // Validate cycle if parentInGroupItemId is set
        if (input.ParentInGroupItemId is not null)
        {
            // For a new item, no cycle possible from itself, but validate parent exists
            await _cycleValidator.EnsureNoCycleAsync(
                Guid.Empty, // new item has no Id yet — just validate parent chain
                input.ParentInGroupItemId,
                input.GroupCode,
                input.TenantId,
                input.OrgId,
                cancellationToken).ConfigureAwait(false);
        }

        var entity = new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = input.GroupCode,
            Code = input.Code,
            Name = input.Name,
            TenantId = input.TenantId,
            OrgId = input.OrgId,
            ParentItemId = input.ParentItemId,
            ParentInGroupItemId = input.ParentInGroupItemId,
            SortOrder = input.SortOrder,
            Metadata = input.Metadata,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

        _db.CatalogItems.Add(entity);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(input.GroupCode, input.TenantId, input.OrgId, cancellationToken).ConfigureAwait(false);
        return entity;
    }

    /// <inheritdoc />
    public async Task<CatalogItemEntity> UpdateItemAsync(
        UpdateCatalogItemInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.GroupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Code);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Name);

        var entity = await FindItemRequiredAsync(input.GroupCode, input.Code, input.TenantId, input.OrgId, cancellationToken)
            .ConfigureAwait(false);

        // Validate cycle if changing parentInGroupItemId (CAT-BR-022)
        if (input.ParentInGroupItemId != entity.ParentInGroupItemId && input.ParentInGroupItemId is not null)
        {
            await _cycleValidator.EnsureNoCycleAsync(
                entity.Id,
                input.ParentInGroupItemId,
                input.GroupCode,
                input.TenantId,
                input.OrgId,
                cancellationToken).ConfigureAwait(false);
        }

        // Code is immutable (CAT-BR-026) — the input.Code is used to find, not to change
        entity.Name = input.Name;
        entity.ParentItemId = input.ParentItemId;
        entity.ParentInGroupItemId = input.ParentInGroupItemId;
        entity.SortOrder = input.SortOrder;
        entity.IsActive = input.IsActive;
        entity.Metadata = input.Metadata;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(input.GroupCode, input.TenantId, input.OrgId, cancellationToken).ConfigureAwait(false);
        return entity;
    }

    /// <inheritdoc />
    public async Task DeleteItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemCode);

        var entity = await FindItemRequiredAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        if (entity.IsSystem)
            throw new ConflictException(CatalogErrorCode.CannotDeleteSystemItem);

        // Check usage (CAT-BR-013)
        await _usageGuard.EnsureNotInUseAsync(entity.Id, cancellationToken).ConfigureAwait(false);

        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Override / Revert ─────────────────────

    /// <inheritdoc />
    public async Task<CatalogItemEntity> OverrideItemAsync(
        OverrideCatalogItemInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.GroupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(input.Code);

        // Find base item from a broader scope
        var baseItem = await FindBaseItemAsync(input.GroupCode, input.Code, input.TenantId, input.OrgId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CatalogErrorCode.ItemNotFound);

        // Check if override already exists at this scope
        var existing = await _db.CatalogItems
            .FirstOrDefaultAsync(i =>
                i.GroupCode == input.GroupCode
                && i.Code == input.Code
                && i.TenantId == input.TenantId
                && i.OrgId == input.OrgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        // F4: Validate cycle if ParentInGroupItemId is set (CAT-AC-022)
        if (input.ParentInGroupItemId is not null)
        {
            await _cycleValidator.EnsureNoCycleAsync(
                existing?.Id ?? Guid.Empty,
                input.ParentInGroupItemId,
                input.GroupCode,
                input.TenantId,
                input.OrgId,
                cancellationToken).ConfigureAwait(false);
        }

        CatalogItemEntity result;
        if (existing is not null)
        {
            // Update existing override
            existing.Name = input.Name ?? baseItem.Name;
            existing.ParentItemId = input.ParentItemId;
            existing.ParentInGroupItemId = input.ParentInGroupItemId;
            existing.SortOrder = input.SortOrder ?? baseItem.SortOrder;
            existing.IsActive = input.IsActive ?? baseItem.IsActive;
            existing.Metadata = input.Metadata ?? baseItem.Metadata;
            existing.UpdatedAt = DateTime.UtcNow;
            result = existing;
        }
        else
        {
            // Create shadow row (CAT-BR-016: override affects only 1 item)
            result = new CatalogItemEntity
            {
                Id = Guid.NewGuid(),
                GroupCode = input.GroupCode,
                Code = input.Code,
                Name = input.Name ?? baseItem.Name,
                TenantId = input.TenantId,
                OrgId = input.OrgId,
                ParentItemId = input.ParentItemId,
                ParentInGroupItemId = input.ParentInGroupItemId,
                SortOrder = input.SortOrder ?? baseItem.SortOrder,
                IsActive = input.IsActive ?? baseItem.IsActive,
                Metadata = input.Metadata ?? baseItem.Metadata,
                CreatedAt = DateTime.UtcNow,
            };
            _db.CatalogItems.Add(result);
        }

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(input.GroupCode, input.TenantId, input.OrgId, cancellationToken).ConfigureAwait(false);
        return result;
    }

    /// <inheritdoc />
    public async Task RevertOverrideAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemCode);

        // Find the override at current scope
        var entity = await _db.CatalogItems
            .FirstOrDefaultAsync(i =>
                i.GroupCode == groupCode
                && i.Code == itemCode
                && i.TenantId == tenantId
                && i.OrgId == orgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        if (entity is null)
            throw new NotFoundException(CatalogErrorCode.NoOverrideToRevert);

        // Ensure there is a base item at a broader scope to revert to
        var baseItem = await FindBaseItemAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        if (baseItem is null)
            throw new NotFoundException(CatalogErrorCode.NoOverrideToRevert);

        // Soft-delete the override
        entity.IsDeleted = true;
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Hide / Deactivate ─────────────────────

    /// <inheritdoc />
    public async Task HideItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemCode);

        // CAT-BR-015: cannot hide item with children in effective tree
        await EnsureNoChildrenInEffectiveTreeAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);

        // Check usage before hiding
        var resolvedId = await ResolveEffectiveItemIdAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        if (resolvedId is Guid id)
            await _usageGuard.EnsureNotInUseAsync(id, cancellationToken).ConfigureAwait(false);

        await UpsertOverrideAsync(groupCode, itemCode, tenantId, orgId, isHidden: true, isActive: null, cancellationToken)
            .ConfigureAwait(false);

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeactivateItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(groupCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(itemCode);

        // Check usage before deactivating
        var resolvedId = await ResolveEffectiveItemIdAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        if (resolvedId is Guid id)
            await _usageGuard.EnsureNotInUseAsync(id, cancellationToken).ConfigureAwait(false);

        await UpsertOverrideAsync(groupCode, itemCode, tenantId, orgId, isHidden: null, isActive: false, cancellationToken)
            .ConfigureAwait(false);

        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateCacheAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Cache invalidation ─────────────────────

    /// <summary>
    /// Invalidate cache with SAD §7 cascading:
    /// System write → clear all Tenant + Org scopes for this group.
    /// Tenant write → clear all Org scopes for that tenant + group.
    /// Org write → clear exact scope only.
    /// </summary>
    private async Task InvalidateCacheAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        if (_cache is null)
            return;

        // Always invalidate exact scope
        await _cache.InvalidateAsync(groupCode, tenantId, orgId, cancellationToken).ConfigureAwait(false);

        if (tenantId is null && orgId is null)
        {
            // System scope: also invalidate all narrower scopes for this group
            var narrowerScopes = await _db.CatalogItems
                .Where(i => i.GroupCode == groupCode && !i.IsDeleted && i.TenantId != null)
                .Select(i => new { i.TenantId, i.OrgId })
                .Distinct()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var s in narrowerScopes)
                await _cache.InvalidateAsync(groupCode, s.TenantId, s.OrgId, cancellationToken).ConfigureAwait(false);
        }
        else if (tenantId is not null && orgId is null)
        {
            // Tenant scope: also invalidate all Org scopes under this tenant for this group
            var orgIds = await _db.CatalogItems
                .Where(i => i.GroupCode == groupCode && i.TenantId == tenantId && i.OrgId != null && !i.IsDeleted)
                .Select(i => i.OrgId)
                .Distinct()
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            foreach (var o in orgIds)
                await _cache.InvalidateAsync(groupCode, tenantId, o, cancellationToken).ConfigureAwait(false);
        }
        // Org scope: only exact invalidation needed (done above)
    }

    // ───────────────────── Private helpers ─────────────────────

    private async Task<CatalogGroupEntity> FindGroupRequiredAsync(
        string code,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        return await _db.CatalogGroups
            .FirstOrDefaultAsync(g =>
                g.Code == code
                && g.TenantId == tenantId
                && g.OrgId == orgId
                && !g.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CatalogErrorCode.GroupNotFound);
    }

    private async Task<CatalogGroupEntity?> FindGroupByCodeAsync(
        string code,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        // Look for the group at the most specific applicable scope, then broader
        return await _db.CatalogGroups
            .Where(g => g.Code == code && !g.IsDeleted)
            .Where(g =>
                (g.TenantId == tenantId && g.OrgId == orgId)
                || (g.TenantId == tenantId && g.OrgId == null)
                || (g.TenantId == null && g.OrgId == null))
            .OrderByDescending(g => g.OrgId != null ? 3 : g.TenantId != null ? 2 : 1)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<CatalogItemEntity> FindItemRequiredAsync(
        string groupCode,
        string code,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        return await _db.CatalogItems
            .FirstOrDefaultAsync(i =>
                i.GroupCode == groupCode
                && i.Code == code
                && i.TenantId == tenantId
                && i.OrgId == orgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CatalogErrorCode.ItemNotFound);
    }

    /// <summary>Find the base item at a broader scope (System or Tenant when current is Org/Tenant).</summary>
    private async Task<CatalogItemEntity?> FindBaseItemAsync(
        string groupCode,
        string code,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        // The base is at a scope strictly broader than (tenantId, orgId).
        return await _db.CatalogItems
            .Where(i =>
                i.GroupCode == groupCode
                && i.Code == code
                && !i.IsDeleted
                && (
                    // Current is Org → base is Tenant or System
                    (orgId != null && (
                        (i.TenantId == tenantId && i.OrgId == null)
                        || (i.TenantId == null && i.OrgId == null)
                    ))
                    // Current is Tenant → base is System
                    || (orgId == null && tenantId != null && i.TenantId == null && i.OrgId == null)
                ))
            .OrderBy(i => i.TenantId == null ? 1 : 2) // prefer System (broadest)
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Resolve the effective item Id for a code (broadest scope Id).</summary>
    private async Task<Guid?> ResolveEffectiveItemIdAsync(
        string groupCode,
        string code,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        var allVersions = await _db.CatalogItems
            .AsNoTracking()
            .Where(i =>
                i.GroupCode == groupCode
                && i.Code == code
                && !i.IsDeleted
                && (
                    (i.TenantId == null && i.OrgId == null)
                    || (tenantId != null && i.TenantId == tenantId && i.OrgId == null)
                    || (tenantId != null && orgId != null && i.TenantId == tenantId && i.OrgId == orgId)
                ))
            .OrderBy(i => i.TenantId == null ? 1 : i.OrgId == null ? 2 : 3) // broadest first
            .FirstOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

        return allVersions?.Id;
    }

    /// <summary>
    /// Create or update an override at the current scope with hide/deactivate flags.
    /// CAT-BR-023: override stores parent (use override's parent if set, else base's).
    /// </summary>
    private async Task UpsertOverrideAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        bool? isHidden,
        bool? isActive,
        CancellationToken cancellationToken)
    {
        // Find existing at current scope
        var existing = await _db.CatalogItems
            .FirstOrDefaultAsync(i =>
                i.GroupCode == groupCode
                && i.Code == itemCode
                && i.TenantId == tenantId
                && i.OrgId == orgId
                && !i.IsDeleted,
                cancellationToken)
            .ConfigureAwait(false);

        if (existing is not null)
        {
            if (isHidden is bool h)
                existing.IsHidden = h;
            if (isActive is bool a)
                existing.IsActive = a;
            existing.UpdatedAt = DateTime.UtcNow;
            return;
        }

        // Need a base to create override from
        var baseItem = await FindBaseItemAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundException(CatalogErrorCode.ItemNotFound);

        // CAT-BR-023: override stores parent from base
        var entity = new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = groupCode,
            Code = itemCode,
            Name = baseItem.Name,
            TenantId = tenantId,
            OrgId = orgId,
            ParentItemId = baseItem.ParentItemId,
            ParentInGroupItemId = baseItem.ParentInGroupItemId,
            SortOrder = baseItem.SortOrder,
            IsActive = isActive ?? baseItem.IsActive,
            IsHidden = isHidden ?? false,
            Metadata = baseItem.Metadata,
            CreatedAt = DateTime.UtcNow,
        };

        _db.CatalogItems.Add(entity);
    }

    /// <summary>
    /// CAT-BR-015: Ensure the item has no children in the effective tree before hiding.
    /// </summary>
    private async Task EnsureNoChildrenInEffectiveTreeAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken)
    {
        // Resolve the effective Id for the item being hidden
        var effectiveId = await ResolveEffectiveItemIdAsync(groupCode, itemCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        if (effectiveId is null)
            throw new NotFoundException(CatalogErrorCode.ItemNotFound);

        // Load all items in group across scopes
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

        // Build effective tree and check if any effective item points to effectiveId as parent
        var byCode = allItems
            .GroupBy(i => i.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var group in byCode)
        {
            if (string.Equals(group.Key, itemCode, StringComparison.OrdinalIgnoreCase))
                continue; // skip the item itself

            var sorted = group.OrderByDescending(i => i.OrgId is not null ? 3 : i.TenantId is not null ? 2 : 1).ToList();
            var winner = sorted[0];
            var baseItem = sorted[^1];

            // Check intra-group parent
            var parentInGroupId = winner.ParentInGroupItemId ?? baseItem.ParentInGroupItemId;
            if (parentInGroupId is not null)
            {
                // Map parent raw Id → code to see if it matches the item being hidden
                var parentCode = allItems.FirstOrDefault(i => i.Id == parentInGroupId)?.Code;
                if (parentCode is not null
                    && string.Equals(parentCode, itemCode, StringComparison.OrdinalIgnoreCase))
                {
                    if (!winner.IsHidden)
                        throw new ConflictException(CatalogErrorCode.CannotHideItemWithChildren);
                }
            }
        }
    }
}