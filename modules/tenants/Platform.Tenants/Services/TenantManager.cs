using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Tenants.Models;
using Platform.Tenants.Persistence;

namespace Platform.Tenants.Services;

public sealed class TenantManager<TTenant> : ITenantManager
    where TTenant : class, ITenantCatalogEntity
{
    /// <summary>Chặn vòng cha-con hỏng dữ liệu khi đi ngược chuỗi.</summary>
    private const int MaxDepth = 64;

    private readonly ITenantStore<TTenant> _store;

    public TenantManager(ITenantStore<TTenant> store)
    {
        _store = store;
    }

    public async Task<TenantDescriptor> CreateAsync(CreateTenantInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, TenantCatalogLimits.NameMaxLength);
        var connectionString = NormalizeOptionalConnectionString(input.ConnectionString);

        if (await _store.CodeExistsAsync(code, null, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(TenantErrorCode.CodeAlreadyExists);

        var id = Guid.NewGuid();
        await EnsureParentAsync(id, input.ParentId, cancellationToken).ConfigureAwait(false);

        var entity = CreateEntity(id);
        entity.Code = code;
        entity.Name = name;
        entity.LockLevel = CatalogLockLevel.None;
        entity.ParentId = input.ParentId;
        entity.ConnectionString = connectionString;

        await _store.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TenantDescriptor> UpdateAsync(
        Guid id,
        UpdateTenantInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var entity = await FindRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var name = NormalizeRequired(input.Name, TenantCatalogLimits.NameMaxLength);

        // BR-001: mã tenant không đổi sau khi tạo.
        if (!string.IsNullOrWhiteSpace(input.Code))
        {
            var code = NormalizeCode(input.Code);
            if (!string.Equals(entity.Code, code, StringComparison.Ordinal))
                throw new BadRequestException(TenantErrorCode.CodeImmutable);
        }

        entity.Name = name;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TenantDescriptor> SetLockAsync(
        Guid id,
        CatalogLockLevel level,
        CancellationToken cancellationToken = default)
    {
        if (!CatalogLock.IsDefined(level))
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        var entity = await FindRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        entity.LockLevel = level;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TenantDescriptor> SetParentAsync(
        Guid id,
        Guid? parentTenantId,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        await EnsureParentAsync(id, parentTenantId, cancellationToken).ConfigureAwait(false);
        entity.ParentId = parentTenantId;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TenantDescriptor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _store.FindTrackedAsync(id, cancellationToken).ConfigureAwait(false);
        return entity is null
            ? null
            : await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<TenantDescriptor?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeCode(code);
        var entity = await _store.FindByCodeAsync(normalized, cancellationToken).ConfigureAwait(false);
        return entity is null
            ? null
            : await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetConnectionStringAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await FindRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var effective = await EffectiveLockAsync(entity, cancellationToken).ConfigureAwait(false);
        if (effective == CatalogLockLevel.ReadWrite)
            throw new ConflictException(TenantErrorCode.Inactive);

        return entity.ConnectionString;
    }

    public async Task<TenantDescriptor> SetConnectionStringOnceAsync(
        Guid id,
        string? connectionString,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(entity.ConnectionString))
            throw new ConflictException(TenantErrorCode.ConnectionAlreadySet);

        entity.ConnectionString = NormalizeConnectionString(connectionString);
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await DescribeAsync(entity, includeConnectionString: true, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TenantDescriptor>> ListAsync(
        ListTenantsQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        var all = await _store.ListAllAsync(cancellationToken).ConfigureAwait(false);
        var effective = EffectiveLockMap(all);
        return Filter(all, query)
            .Select(entity => ToDescriptor(entity, effective[entity.Id], includeConnectionString: false))
            .ToArray();
    }

    public async Task<IReadOnlyList<TenantDescriptor>> ListSubtreeAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var all = await _store.ListAllAsync(cancellationToken).ConfigureAwait(false);
        var byId = all.ToDictionary(entity => entity.Id);
        if (!byId.ContainsKey(tenantId))
            throw new NotFoundException(TenantErrorCode.NotFound);

        var effective = EffectiveLockMap(all);
        var children = all.ToLookup(entity => entity.ParentId);
        var ids = new List<Guid>();
        var seen = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(tenantId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!seen.Add(current) || !byId.ContainsKey(current))
                continue;

            ids.Add(current);
            foreach (var child in children[current])
                queue.Enqueue(child.Id);
        }

        return ids
            .Select(id => ToDescriptor(byId[id], effective[id], includeConnectionString: false))
            .ToArray();
    }

    private async Task EnsureParentAsync(Guid id, Guid? parentTenantId, CancellationToken cancellationToken)
    {
        if (parentTenantId is null)
            return;

        if (parentTenantId == Guid.Empty || parentTenantId == id)
            throw new BadRequestException(TenantErrorCode.InvalidParent);

        // BR-008: không tạo tenant con dưới tenant đang khoá (ghi hoặc hẳn).
        // Mức thật của cha = mức cao nhất trên chuỗi cha.
        var cursor = parentTenantId;
        var guard = 0;
        var parentEffective = CatalogLockLevel.None;
        while (cursor is Guid parentId)
        {
            var isCycle = parentId == id || ++guard > MaxDepth;
            if (isCycle)
                throw new BadRequestException(TenantErrorCode.InvalidParent);

            var parent = await _store.FindTrackedAsync(parentId, cancellationToken).ConfigureAwait(false);
            if (parent is null)
                throw new NotFoundException(TenantErrorCode.NotFound);

            parentEffective = CatalogLock.Max(parentEffective, parent.LockLevel);
            cursor = parent.ParentId;
        }

        if (parentEffective != CatalogLockLevel.None)
            throw new ConflictException(TenantErrorCode.ParentInactive);
    }

    /// <summary>Mức khoá thật của một tenant: đi ngược chuỗi cha (mỗi cấp một lần đọc).</summary>
    private async Task<CatalogLockLevel> EffectiveLockAsync(TTenant entity, CancellationToken cancellationToken)
    {
        var level = entity.LockLevel;
        var cursor = entity.ParentId;
        var guard = 0;
        while (level != CatalogLockLevel.ReadWrite && cursor is Guid parentId && ++guard <= MaxDepth)
        {
            var parent = await _store.FindTrackedAsync(parentId, cancellationToken).ConfigureAwait(false);
            if (parent is null)
                break;

            level = CatalogLock.Max(level, parent.LockLevel);
            cursor = parent.ParentId;
        }

        return level;
    }

    /// <summary>Mức khoá thật của mọi tenant trong danh sách — tính trên bộ nhớ, không truy vấn lặp.</summary>
    private static Dictionary<Guid, CatalogLockLevel> EffectiveLockMap(IReadOnlyList<TTenant> all)
    {
        var byId = all.ToDictionary(entity => entity.Id);
        var result = new Dictionary<Guid, CatalogLockLevel>(all.Count);
        foreach (var entity in all)
        {
            var level = entity.LockLevel;
            var cursor = entity.ParentId;
            var guard = 0;
            while (level != CatalogLockLevel.ReadWrite
                && cursor is Guid parentId
                && ++guard <= MaxDepth
                && byId.TryGetValue(parentId, out var parent))
            {
                level = CatalogLock.Max(level, parent.LockLevel);
                cursor = parent.ParentId;
            }

            result[entity.Id] = level;
        }

        return result;
    }

    private async Task<TenantDescriptor> DescribeAsync(
        TTenant entity,
        bool includeConnectionString,
        CancellationToken cancellationToken)
    {
        var effective = await EffectiveLockAsync(entity, cancellationToken).ConfigureAwait(false);
        return ToDescriptor(entity, effective, includeConnectionString);
    }

    private async Task<TTenant> FindRequiredAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _store.FindTrackedAsync(id, cancellationToken).ConfigureAwait(false);
        if (entity is null)
            throw new NotFoundException(TenantErrorCode.NotFound);

        return entity;
    }

    private static IEnumerable<TTenant> Filter(IReadOnlyList<TTenant> source, ListTenantsQuery? query)
    {
        IEnumerable<TTenant> rows = source;
        if (query?.LockLevel is CatalogLockLevel level)
            rows = rows.Where(entity => entity.LockLevel == level);

        if (!string.IsNullOrWhiteSpace(query?.Search))
        {
            var term = query.Search.Trim();
            rows = rows.Where(entity =>
                entity.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || entity.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return rows.OrderBy(entity => entity.Code, StringComparer.Ordinal);
    }

    private static TTenant CreateEntity(Guid id)
    {
        var entity = (TTenant)Activator.CreateInstance(typeof(TTenant))!;
        entity.Id = id;
        return entity;
    }

    private static TenantDescriptor ToDescriptor(
        TTenant entity,
        CatalogLockLevel effectiveLockLevel,
        bool includeConnectionString) =>
        new()
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            LockLevel = entity.LockLevel,
            EffectiveLockLevel = effectiveLockLevel,
            ParentId = entity.ParentId,
            ConnectionString = includeConnectionString ? entity.ConnectionString : null,
        };

    private static string NormalizeCode(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        var normalized = TenantCatalogLimits.NormalizeCode(trimmed);
        if (normalized.Length > TenantCatalogLimits.CodeMaxLength)
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        return normalized;
    }

    private static string NormalizeRequired(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        return trimmed;
    }

    private static string NormalizeConnectionString(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > TenantCatalogLimits.ConnectionStringMaxLength)
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        return trimmed;
    }

    private static string NormalizeOptionalConnectionString(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length > TenantCatalogLimits.ConnectionStringMaxLength)
            throw new BadRequestException(TenantErrorCode.InvalidInput);

        return trimmed;
    }
}
