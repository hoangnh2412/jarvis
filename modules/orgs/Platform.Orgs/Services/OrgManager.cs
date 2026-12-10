using Platform.Tenants;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Abstractions.Events;
using Platform.Orgs.Hooks;
using Platform.Orgs.Models;
using Platform.Orgs.Persistence;
using Platform.Tenants.Services;

namespace Platform.Orgs.Services;

/// <summary>
/// CRUD catalog theo ambient tenant. Cột chuẩn do manager ghi; host mở rộng qua <see cref="IOrgCatalogHooks{TOrg}"/>.
/// Descriptor kèm mức khoá thật — đọc tenant qua <see cref="ITenantManager"/> (ADR 2026-11-19 realm-scope-lock D4).
/// </summary>
public sealed class OrgManager<TOrg, TTenant> : IOrgManager
    where TOrg : class, IOrgManagementEntity
    where TTenant : class, ICurrentTenantIdentity
{
    /// <summary>Chặn vòng cha-con hỏng dữ liệu khi đi ngược chuỗi.</summary>
    private const int MaxDepth = 64;

    private readonly IOrgStore<TOrg> _store;
    private readonly ICurrentTenant<TTenant> _currentTenant;
    private readonly IOrgCatalogHooks<TOrg> _hooks;
    private readonly IOrgCatalogEventPublisher _eventPublisher;
    private readonly IOrgTenantVisibility _visibility;
    private readonly OrgLockEvaluator<TOrg> _locks;
    private readonly ITenantManager _tenants;

    public OrgManager(
        IOrgStore<TOrg> store,
        ICurrentTenant<TTenant> currentTenant,
        IOrgCatalogHooks<TOrg> hooks,
        IOrgCatalogEventPublisher eventPublisher,
        IOrgTenantVisibility visibility,
        ITenantManager tenants)
    {
        _store = store;
        _currentTenant = currentTenant;
        _hooks = hooks;
        _eventPublisher = eventPublisher;
        _visibility = visibility;
        _locks = new OrgLockEvaluator<TOrg>(store, tenants);
        _tenants = tenants;
    }

    public async Task<OrgDescriptor> CreateAsync(CreateOrgInput input, CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        return await CreateInTenantAsync(tenantId, input, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor> CreateInTenantAsync(
        Guid tenantId,
        CreateOrgInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureTenantId(tenantId);
        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, OrgCatalogLimits.NameMaxLength);

        // Org lưu trên Master, không có FK tới tenant — kiểm tenant có trong catalog trước khi ghi (tránh org mồ côi).
        _ = await _tenants.GetByIdAsync(tenantId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(TenantErrorCode.NotFound);

        var entity = CreateEntity(Guid.NewGuid());
        ApplyStandardCreateFields(entity, tenantId, code, name, input.ParentId);

        var context = new OrgCatalogCreateHookContext<TOrg>
        {
            TenantId = tenantId,
            Input = input,
            Entity = entity,
        };

        try
        {
            await _hooks.ValidateCreateAsync(context, cancellationToken).ConfigureAwait(false);

            var codeTaken = await _store.CodeExistsAsync(tenantId, code, null, cancellationToken).ConfigureAwait(false);
            if (codeTaken)
                throw new ConflictException(OrgErrorCode.CodeAlreadyExists);

            await EnsureParentAsync(tenantId, entity.Id, input.ParentId, cancellationToken).ConfigureAwait(false);
            await _hooks.PrepareCreateAsync(context, cancellationToken).ConfigureAwait(false);
            ApplyStandardCreateFields(entity, tenantId, code, name, input.ParentId);

            await _store.AddAsync(entity, cancellationToken).ConfigureAwait(false);
            await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            context.Succeeded = true;
            await _hooks.SuccessCreateAsync(context, cancellationToken).ConfigureAwait(false);

            var descriptor = await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
            await _eventPublisher.PublishAsync(
                new OrgCreatedEvent(tenantId, entity.Id, DateTimeOffset.UtcNow, descriptor),
                cancellationToken).ConfigureAwait(false);
            return descriptor;
        }
        catch (Exception ex)
        {
            context.Exception = ex;
            await _hooks.ErrorCreateAsync(context, cancellationToken).ConfigureAwait(false);
            throw;
        }
        finally
        {
            await _hooks.FinallyCreateAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<OrgDescriptor> UpdateAsync(
        Guid id,
        UpdateOrgInput input,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        return await UpdateInTenantAsync(tenantId, id, input, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor> UpdateInTenantAsync(
        Guid tenantId,
        Guid id,
        UpdateOrgInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        EnsureTenantId(tenantId);
        var entity = await FindRequiredAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, OrgCatalogLimits.NameMaxLength);
        var beforeCode = entity.Code;
        var beforeName = entity.Name;

        // Mã Org không đổi sau khi tạo — nhất quán với Tenant (TenantManager.UpdateAsync BR-001).
        if (!string.Equals(entity.Code, code, StringComparison.Ordinal))
            throw new BadRequestException(OrgErrorCode.CodeImmutable);

        var context = new OrgCatalogUpdateHookContext<TOrg>
        {
            TenantId = tenantId,
            Input = input,
            Entity = entity,
        };

        try
        {
            await _hooks.ValidateUpdateAsync(context, cancellationToken).ConfigureAwait(false);

            var codeTaken = await _store.CodeExistsAsync(tenantId, code, id, cancellationToken).ConfigureAwait(false);
            if (codeTaken)
                throw new ConflictException(OrgErrorCode.CodeAlreadyExists);

            ApplyStandardUpdateFields(entity, tenantId, code, name);
            await _hooks.PrepareUpdateAsync(context, cancellationToken).ConfigureAwait(false);
            ApplyStandardUpdateFields(entity, tenantId, code, name);

            await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            context.Succeeded = true;
            await _hooks.SuccessUpdateAsync(context, cancellationToken).ConfigureAwait(false);

            var descriptor = await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
            await _eventPublisher.PublishAsync(
                new OrgUpdatedEvent(
                    tenantId,
                    entity.Id,
                    DateTimeOffset.UtcNow,
                    Diff(beforeCode, beforeName, entity)),
                cancellationToken).ConfigureAwait(false);
            return descriptor;
        }
        catch (Exception ex)
        {
            context.Exception = ex;
            await _hooks.ErrorUpdateAsync(context, cancellationToken).ConfigureAwait(false);
            throw;
        }
        finally
        {
            await _hooks.FinallyUpdateAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<OrgDescriptor> SetLockAsync(
        Guid id,
        CatalogLockLevel level,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        return await SetLockInTenantAsync(tenantId, id, level, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor> SetLockInTenantAsync(
        Guid tenantId,
        Guid id,
        CatalogLockLevel level,
        CancellationToken cancellationToken = default)
    {
        EnsureTenantId(tenantId);
        if (!CatalogLock.IsDefined(level))
            throw new BadRequestException(OrgErrorCode.InvalidInput);

        var entity = await FindRequiredAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
        var beforeLevel = entity.LockLevel;
        var context = new OrgCatalogUpdateHookContext<TOrg>
        {
            TenantId = tenantId,
            Input = null,
            Entity = entity,
        };

        try
        {
            await _hooks.ValidateUpdateAsync(context, cancellationToken).ConfigureAwait(false);

            entity.LockLevel = level;
            await _hooks.PrepareUpdateAsync(context, cancellationToken).ConfigureAwait(false);
            entity.TenantId = tenantId;
            entity.LockLevel = level;

            await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

            context.Succeeded = true;
            await _hooks.SuccessUpdateAsync(context, cancellationToken).ConfigureAwait(false);

            var descriptor = await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
            await _eventPublisher.PublishAsync(
                new OrgUpdatedEvent(
                    tenantId,
                    entity.Id,
                    DateTimeOffset.UtcNow,
                    beforeLevel == entity.LockLevel
                        ? []
                        : [new OrgFieldChange("LockLevel", beforeLevel.ToString(), entity.LockLevel.ToString())]),
                cancellationToken).ConfigureAwait(false);
            return descriptor;
        }
        catch (Exception ex)
        {
            context.Exception = ex;
            await _hooks.ErrorUpdateAsync(context, cancellationToken).ConfigureAwait(false);
            throw;
        }
        finally
        {
            await _hooks.FinallyUpdateAsync(context, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task<OrgDescriptor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        return await GetByIdInTenantAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor?> GetByIdInTenantAsync(
        Guid tenantId,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        EnsureTenantId(tenantId);
        var entity = await _store.FindTrackedAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
        return entity is null ? null : await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        return await GetByCodeInTenantAsync(tenantId, code, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor?> GetByCodeInTenantAsync(
        Guid tenantId,
        string code,
        CancellationToken cancellationToken = default)
    {
        EnsureTenantId(tenantId);
        var normalized = NormalizeCode(code);
        var entity = await _store.FindByCodeAsync(tenantId, normalized, cancellationToken).ConfigureAwait(false);
        return entity is null ? null : await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<OrgDescriptor>> ListCatalogAsync(
        ListOrgsQuery? query = null,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default) =>
        _locks.ListCatalogAsync(tenantId, query?.LockLevel, query?.Search, cancellationToken);

    public async Task<OrgDescriptor?> GetCatalogByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _store.FindAnyAsync(id, cancellationToken).ConfigureAwait(false);
        return entity is null ? null : await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<OrgDescriptor>> ListAsync(
        ListOrgsQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
        var visible = await _visibility.ListVisibleTenantIdsAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return await _locks
            .ListAsync(visible.Distinct().ToArray(), query?.LockLevel, query?.Search, cancellationToken)
            .ConfigureAwait(false);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _ = id;
        cancellationToken.ThrowIfCancellationRequested();
        throw new ConflictException(OrgErrorCode.HardDeleteDisabled);
    }

    private static IReadOnlyList<OrgFieldChange> Diff(string beforeCode, string beforeName, TOrg entity)
    {
        var changes = new List<OrgFieldChange>();
        if (!string.Equals(beforeCode, entity.Code, StringComparison.Ordinal))
            changes.Add(new OrgFieldChange("Code", beforeCode, entity.Code));
        if (!string.Equals(beforeName, entity.Name, StringComparison.Ordinal))
            changes.Add(new OrgFieldChange("Name", beforeName, entity.Name));
        return changes;
    }

    /// <summary>
    /// Cha hợp lệ (cùng tenant, không vòng) và mức thật của cha — gộp tenant, org gốc … cha.
    /// BR-008: không tạo Org dưới tenant đang khoá (ghi hoặc hẳn).
    /// Org cha khoá đọc-ghi thì cũng không tạo con (ADR 2026-11-19 realm-scope-lock D4).
    /// </summary>
    private async Task EnsureParentAsync(
        Guid tenantId,
        Guid orgId,
        Guid? parentId,
        CancellationToken cancellationToken)
    {
        // BR-008: tenant đang khoá (ghi hoặc hẳn) → không tạo Org.
        var tenantLevel = await _locks.TenantLevelAsync(tenantId, cancellationToken).ConfigureAwait(false);
        if (tenantLevel != CatalogLockLevel.None)
            throw new ConflictException(OrgErrorCode.Inactive);

        if (parentId is not null)
        {
            var isInvalid = parentId == Guid.Empty || parentId == orgId;
            if (isInvalid)
                throw new BadRequestException(OrgErrorCode.InvalidParent);

            var chainLevel = await EnsureParentChainAsync(tenantId, orgId, parentId.Value, cancellationToken)
                .ConfigureAwait(false);

            // Org cha khoá đọc-ghi → không tạo con.
            if (chainLevel == CatalogLockLevel.ReadWrite)
                throw new ConflictException(OrgErrorCode.Inactive);
        }
    }

    /// <summary>Đi ngược chuỗi org cha; trả mức cao nhất trên chuỗi.</summary>
    private async Task<CatalogLockLevel> EnsureParentChainAsync(
        Guid tenantId,
        Guid orgId,
        Guid parentId,
        CancellationToken cancellationToken)
    {
        var level = CatalogLockLevel.None;
        Guid? cursor = parentId;
        var guard = 0;
        while (cursor is Guid currentParentId)
        {
            var isCycle = currentParentId == orgId || ++guard > MaxDepth;
            if (isCycle)
                throw new BadRequestException(OrgErrorCode.InvalidParent);

            var parent = await _store.FindTrackedAsync(tenantId, currentParentId, cancellationToken)
                .ConfigureAwait(false);
            if (parent is null)
                throw new NotFoundException(OrgErrorCode.NotFound);

            if (parent.TenantId != tenantId)
                throw new BadRequestException(OrgErrorCode.InvalidParent);

            level = CatalogLock.Max(level, parent.LockLevel);
            cursor = parent.ParentId;
        }

        return level;
    }

    private static TOrg CreateEntity(Guid id)
    {
        var entity = (TOrg)Activator.CreateInstance(typeof(TOrg))!;
        entity.Id = id;
        return entity;
    }

    private static void ApplyStandardCreateFields(TOrg entity, Guid tenantId, string code, string name, Guid? parentId)
    {
        entity.TenantId = tenantId;
        entity.Code = code;
        entity.Name = name;
        entity.LockLevel = CatalogLockLevel.None;
        entity.ParentId = parentId;
    }

    private static void ApplyStandardUpdateFields(TOrg entity, Guid tenantId, string code, string name)
    {
        entity.TenantId = tenantId;
        entity.Code = code;
        entity.Name = name;
    }

    private async Task<TOrg> FindRequiredAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var entity = await _store.FindTrackedAsync(tenantId, id, cancellationToken).ConfigureAwait(false);
        if (entity is null)
            throw new NotFoundException(OrgErrorCode.NotFound);

        return entity;
    }

    private async Task<Guid> RequireTenantIdAsync(CancellationToken cancellationToken)
    {
        var tenantId = await _currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        if (tenantId is null || tenantId == Guid.Empty)
            throw new BadRequestException(OrgErrorCode.TenantRequired);

        return tenantId.Value;
    }

    private static void EnsureTenantId(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
            throw new BadRequestException(OrgErrorCode.TenantRequired);
    }

    private static string NormalizeCode(string? value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            throw new BadRequestException(OrgErrorCode.InvalidInput);

        var normalized = OrgCatalogLimits.NormalizeCode(trimmed);
        if (normalized.Length > OrgCatalogLimits.CodeMaxLength)
            throw new BadRequestException(OrgErrorCode.InvalidInput);

        return normalized;
    }

    private static string NormalizeRequired(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        var tooLong = trimmed.Length > maxLength;
        if (trimmed.Length == 0 || tooLong)
            throw new BadRequestException(OrgErrorCode.InvalidInput);

        return trimmed;
    }
}
