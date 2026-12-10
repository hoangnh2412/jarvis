using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Platform.Caching;
using Platform.Common.Encryption;
using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Setting.Definitions;
using Platform.Modules.Setting.Models;
using Platform.Modules.Setting.Validation;

namespace Platform.Modules.Setting.Services;

/// <summary>
/// Triển khai mặc định của <see cref="ISettingManager"/>.
/// Hỗ trợ 3 phạm vi: Platform / Tenant / Org (SET-BR-001) với fallback chain (SET-BR-015).
/// </summary>
/// <typeparam name="TSetting">Entity concrete của host (implement <see cref="ISettingEntity"/>).</typeparam>
/// <typeparam name="TUnitOfWork">Unit of Work host cung cấp repository.</typeparam>
/// <typeparam name="TTenant">Profile tenant của host (implement <see cref="ICurrentTenantIdentity"/>).</typeparam>
public sealed class SettingManager<TSetting, TUnitOfWork, TTenant> : ISettingManager
    where TSetting : class, ISettingEntity
    where TUnitOfWork : class, IUnitOfWork
    where TTenant : class, ICurrentTenantIdentity
{
    private const string CacheItemName = "Setting";

    private readonly TUnitOfWork _unitOfWork;
    private readonly ICurrentTenant<TTenant> _currentTenant;
    private readonly ISettingDefinitionRegistry _registry;
    private readonly ICacheService _cache;
    private readonly EncryptionOptions _encryptionOptions;
    private readonly ISettingScope _scope;

    public SettingManager(
        TUnitOfWork unitOfWork,
        ICurrentTenant<TTenant> currentTenant,
        ISettingDefinitionRegistry registry,
        ICacheService cache,
        IOptions<EncryptionOptions> encryptionOptions,
        ISettingScope? scope = null)
    {
        _scope = scope ?? new TenantSettingScope();
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _registry = registry;
        _cache = cache;
        _encryptionOptions = encryptionOptions.Value;
    }

    public IReadOnlyList<SettingGroupDefinition> GetGroups() => _registry.GetGroups();

    public IReadOnlyList<SettingDefinition> GetDefinitions(string? group = null) => _registry.GetSettings(group);

    // ───────────────────── Read ─────────────────────

    public async Task<SettingModel?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var definition = _registry.GetSetting(key);
        var canonicalKey = definition?.Key ?? key;
        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);

        if (definition is not null)
        {
            // Fallback chain (SET-BR-015): Org → Tenant → Platform → null
            return await GetWithFallbackAsync(tenantId, orgId, definition, canonicalKey, cancellationToken)
                .ConfigureAwait(false);
        }

        // Key chưa đăng ký Library — đọc DB trực tiếp.
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(cancellationToken).ConfigureAwait(false);
        var entity = (await repo.ListAsync(x => x.Key == canonicalKey && x.OrgId == orgId, cancellationToken).ConfigureAwait(false))
            .FirstOrDefault();
        return entity is null ? null : ToModel(entity);
    }

    public async Task<SettingModel> GetRequiredAsync(string key, CancellationToken cancellationToken = default) =>
        await GetAsync(key, cancellationToken).ConfigureAwait(false)
        ?? throw new NotFoundException(SettingErrorCode.NotFound, $"Setting '{key}' was not found.");

    public async Task<IReadOnlyList<SettingModel>> GetByGroupAsync(string? group, CancellationToken cancellationToken = default)
    {
        var canonicalGroup = ResolveCanonicalGroup(RequireGroup(group));
        var definitions = _registry.GetSettings(canonicalGroup);
        if (definitions.Count == 0)
            return Array.Empty<SettingModel>();

        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);
        var persisted = await GetPersistedGroupAsync(tenantId, orgId, canonicalGroup, cancellationToken).ConfigureAwait(false);
        var byKey = persisted.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

        return definitions
            .Where(d => byKey.ContainsKey(d.Key))
            .Select(d => ToPlaintextModel(byKey[d.Key], d))
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<IReadOnlyList<SettingFormItemModel>> GetFormAsync(string? group, CancellationToken cancellationToken = default)
    {
        var canonicalGroup = ResolveCanonicalGroup(RequireGroup(group));
        var definitions = _registry.GetSettings(canonicalGroup);
        if (definitions.Count == 0)
            throw new NotFoundException(SettingErrorCode.DefinitionNotFound, $"Setting group '{group}' has no registered definitions.");

        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);

        // Load persisted values at current scope.
        var currentPersisted = await GetPersistedGroupAsync(tenantId, orgId, canonicalGroup, cancellationToken).ConfigureAwait(false);
        var currentByKey = currentPersisted.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

        // Load fallback scopes for inherited values (SET-BR-015).
        Dictionary<string, SettingModel>? tenantByKey = null;
        Dictionary<string, SettingModel>? platformByKey = null;

        if (_scope.Level == SettingScopeLevel.Org)
        {
            var tenantPersisted = await GetPersistedGroupAsync(tenantId, null, canonicalGroup, cancellationToken).ConfigureAwait(false);
            tenantByKey = tenantPersisted.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);
        }

        if (_scope.Level == SettingScopeLevel.Org || _scope.Level == SettingScopeLevel.Tenant)
        {
            var platformPersisted = await GetPersistedGroupAsync(PlatformSettingScope.TenantId, null, canonicalGroup, cancellationToken).ConfigureAwait(false);
            platformByKey = platformPersisted.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);
        }

        var result = new List<SettingFormItemModel>(definitions.Count);
        foreach (var definition in definitions)
        {
            if (currentByKey.TryGetValue(definition.Key, out var persistedModel))
            {
                var model = ToPlaintextModel(persistedModel, definition);
                result.Add(BuildFormItem(definition, model.Value, isPersisted: true, inheritedFrom: null));
            }
            else
            {
                // Fallback: Tenant → Platform → DefaultValue
                var (value, inheritedFrom) = ResolveFallbackValue(definition, tenantByKey, platformByKey);
                result.Add(BuildFormItem(definition, value, isPersisted: false, inheritedFrom: inheritedFrom));
            }
        }

        return result;
    }

    // ───────────────────── Write ─────────────────────

    public async Task<SettingModel> CreateAsync(string key, string? value = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var definition = _registry.GetSetting(key)
            ?? throw new NotFoundException(SettingErrorCode.DefinitionNotFound, $"Setting definition '{key}' is not registered.");

        var canonicalKey = definition.Key;
        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(cancellationToken).ConfigureAwait(false);

        if (await repo.AnyAsync(x => x.Key == canonicalKey && x.OrgId == orgId, cancellationToken).ConfigureAwait(false))
            throw new ConflictException(SettingErrorCode.KeyAlreadyExists, $"Setting key '{canonicalKey}' already exists.");

        var plaintext = value ?? definition.DefaultValue ?? string.Empty;
        EnsureSecretCanPersist(definition, plaintext);
        SettingValueValidator.Validate(definition, plaintext);

        var entity = CreateEntity();
        entity.Id = Guid.CreateVersion7();
        entity.TenantId = tenantId;
        entity.OrgId = orgId;
        ApplyDefinitionMetadata(entity, definition);
        entity.Value = PersistValue(plaintext, definition);

        try
        {
            await repo.InsertAsync(entity, cancellationToken).ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception)
        {
            if (await repo.AnyAsync(x => x.Key == canonicalKey && x.OrgId == orgId, cancellationToken).ConfigureAwait(false))
            {
                throw new ConflictException(
                    SettingErrorCode.KeyAlreadyExists,
                    $"Setting key '{canonicalKey}' already exists.");
            }
            throw;
        }

        await InvalidateGroupCacheAsync(tenantId, orgId, definition.Group, cancellationToken).ConfigureAwait(false);
        return ToModel(entity, definition);
    }

    public async Task<SettingModel> GetOrCreateAsync(string key, CancellationToken cancellationToken = default)
    {
        var existing = await GetAsync(key, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
            return existing;

        try
        {
            return await CreateAsync(key, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (ConflictException)
        {
            var createdByOther = await GetAsync(key, cancellationToken).ConfigureAwait(false);
            if (createdByOther is not null)
                return createdByOther;
            throw;
        }
    }

    public async Task<SettingModel> UpdateAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        var definition = _registry.GetSetting(key)
            ?? throw new NotFoundException(SettingErrorCode.DefinitionNotFound, $"Setting definition '{key}' is not registered.");

        var canonicalKey = definition.Key;
        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(cancellationToken).ConfigureAwait(false);
        var entity = await repo.GetByIdAsync(x => x.Key == canonicalKey && x.OrgId == orgId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(SettingErrorCode.NotFound, $"Setting '{canonicalKey}' was not found.");

        EnsureReadOnlyGuard(entity, definition, canonicalKey);

        EnsureSecretCanPersist(definition, value);
        SettingValueValidator.Validate(definition, value);
        ApplyDefinitionMetadata(entity, definition);
        entity.Value = PersistValue(value, definition);
        await repo.UpdateAsync(entity, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateGroupCacheAsync(tenantId, orgId, definition.Group, cancellationToken).ConfigureAwait(false);

        return ToModel(entity, definition);
    }

    public async Task<IReadOnlyList<SettingModel>> SaveGroupAsync(
        string group,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        ArgumentNullException.ThrowIfNull(values);

        if (values.Count == 0)
            throw new ArgumentException("At least one setting value is required.", nameof(values));

        var canonicalGroup = ResolveCanonicalGroup(group);
        var definitions = _registry.GetSettings(canonicalGroup);
        if (definitions.Count == 0)
            throw new NotFoundException(SettingErrorCode.DefinitionNotFound, $"Setting group '{group}' has no registered definitions.");

        var definitionByKey = definitions.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var key in values.Keys)
        {
            if (!definitionByKey.TryGetValue(key, out var definition))
            {
                throw new BadRequestException(
                    SettingErrorCode.DefinitionNotFound,
                    $"Setting key '{key}' is not registered in group '{canonicalGroup}'.");
            }

            if (!string.Equals(definition.Group, canonicalGroup, StringComparison.OrdinalIgnoreCase))
            {
                throw new BadRequestException(
                    SettingErrorCode.DefinitionNotFound,
                    $"Setting key '{key}' does not belong to group '{canonicalGroup}'.");
            }
        }

        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(cancellationToken).ConfigureAwait(false);
        var existing = await repo
            .LoadAsync(x => x.TenantId == tenantId && x.OrgId == orgId && x.Group == canonicalGroup, cancellationToken)
            .ConfigureAwait(false);
        var existingByKey = existing.ToDictionary(x => x.Key, StringComparer.OrdinalIgnoreCase);

        var results = new List<SettingModel>(values.Count);

        foreach (var (key, value) in values)
        {
            var definition = definitionByKey[key];

            EnsureReadOnlyGuard(existingByKey.GetValueOrDefault(definition.Key), definition, definition.Key);
            EnsureSecretCanPersist(definition, value);

            if (existingByKey.TryGetValue(definition.Key, out var entity))
            {
                SettingValueValidator.Validate(definition, value);
                ApplyDefinitionMetadata(entity, definition);
                entity.Value = PersistValue(value, definition);
                await repo.UpdateAsync(entity, cancellationToken).ConfigureAwait(false);
                results.Add(ToModel(entity, definition));
            }
            else
            {
                SettingValueValidator.Validate(definition, value);

                entity = CreateEntity();
                entity.Id = Guid.CreateVersion7();
                entity.TenantId = tenantId;
                entity.OrgId = orgId;
                ApplyDefinitionMetadata(entity, definition);
                entity.Value = PersistValue(value, definition);
                await repo.InsertAsync(entity, cancellationToken).ConfigureAwait(false);
                results.Add(ToModel(entity, definition));
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateGroupCacheAsync(tenantId, orgId, canonicalGroup, cancellationToken).ConfigureAwait(false);

        return results
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var definition = _registry.GetSetting(key);
        var canonicalKey = definition?.Key ?? ResolveCanonicalKey(key);
        var (tenantId, orgId) = await ResolveScopeContextAsync(cancellationToken).ConfigureAwait(false);
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(cancellationToken).ConfigureAwait(false);
        var entity = await repo.GetByIdAsync(x => x.Key == canonicalKey && x.OrgId == orgId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundException(SettingErrorCode.NotFound, $"Setting '{canonicalKey}' was not found.");

        EnsureReadOnlyGuard(entity, definition, canonicalKey);

        var group = definition?.Group ?? entity.Group;
        await repo.DeleteAsync(entity, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await InvalidateGroupCacheAsync(tenantId, orgId, group, cancellationToken).ConfigureAwait(false);
    }

    // ───────────────────── Scope resolution ─────────────────────

    /// <summary>
    /// Resolve (tenantId, orgId) dựa trên <see cref="ISettingScope.Level"/>.
    /// Platform → reserved TenantId + SwitchDbContext; Tenant → current tenant, orgId=null; Org → current tenant + orgId.
    /// </summary>
    private async Task<(Guid tenantId, Guid? orgId)> ResolveScopeContextAsync(CancellationToken cancellationToken)
    {
        switch (_scope.Level)
        {
            case SettingScopeLevel.Platform:
                await _unitOfWork.SwitchDbContextAsync(PlatformSettingScope.TenantId, cancellationToken).ConfigureAwait(false);
                return (PlatformSettingScope.TenantId, null);

            case SettingScopeLevel.Org:
            {
                var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
                var orgId = _scope.OrgId
                    ?? throw new BadRequestException(SettingErrorCode.OrgRequired, "Org context is required to access org-level settings.");
                return (tenantId, orgId);
            }

            default: // Tenant
            {
                var tenantId = await RequireTenantIdAsync(cancellationToken).ConfigureAwait(false);
                return (tenantId, null);
            }
        }
    }

    private async Task<Guid> RequireTenantIdAsync(CancellationToken cancellationToken)
    {
        var tenantId = await _currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        if (tenantId is null || tenantId == Guid.Empty)
            throw new BadRequestException(SettingErrorCode.TenantRequired, "Tenant context is required to access settings.");
        return tenantId.Value;
    }

    // ───────────────────── Fallback chain (SET-BR-015) ─────────────────────

    /// <summary>
    /// Fallback chain for GetAsync: Org → Tenant → Platform → null.
    /// </summary>
    private async Task<SettingModel?> GetWithFallbackAsync(
        Guid tenantId, Guid? orgId,
        SettingDefinition definition, string canonicalKey,
        CancellationToken cancellationToken)
    {
        // 1. Try current scope.
        var group = await GetPersistedGroupAsync(tenantId, orgId, definition.Group, cancellationToken).ConfigureAwait(false);
        var found = group.FirstOrDefault(x => string.Equals(x.Key, canonicalKey, StringComparison.OrdinalIgnoreCase));
        if (found is not null) return ToPlaintextModel(found, definition);

        // 2. Org scope → fallback to Tenant.
        if (_scope.Level == SettingScopeLevel.Org && orgId is not null)
        {
            var tenantGroup = await GetPersistedGroupAsync(tenantId, null, definition.Group, cancellationToken).ConfigureAwait(false);
            found = tenantGroup.FirstOrDefault(x => string.Equals(x.Key, canonicalKey, StringComparison.OrdinalIgnoreCase));
            if (found is not null) return ToPlaintextModel(found, definition);
        }

        // 3. Org/Tenant → fallback to Platform.
        if (_scope.Level != SettingScopeLevel.Platform)
        {
            var platformGroup = await GetPersistedGroupAsync(PlatformSettingScope.TenantId, null, definition.Group, cancellationToken).ConfigureAwait(false);
            found = platformGroup.FirstOrDefault(x => string.Equals(x.Key, canonicalKey, StringComparison.OrdinalIgnoreCase));
            if (found is not null) return ToPlaintextModel(found, definition);
        }

        return null;
    }

    /// <summary>Resolve inherited value for form display.</summary>
    private (string value, string? inheritedFrom) ResolveFallbackValue(
        SettingDefinition definition,
        Dictionary<string, SettingModel>? tenantByKey,
        Dictionary<string, SettingModel>? platformByKey)
    {
        if (tenantByKey is not null && tenantByKey.TryGetValue(definition.Key, out var tenantModel))
            return (ToPlaintextModel(tenantModel, definition).Value, "Tenant");

        if (platformByKey is not null && platformByKey.TryGetValue(definition.Key, out var platformModel))
            return (ToPlaintextModel(platformModel, definition).Value, "Platform");

        return (definition.DefaultValue ?? string.Empty, null);
    }

    // ───────────────────── ReadOnly guard (SET-BR-007) ─────────────────────

    /// <summary>
    /// Checks IsReadOnly on entity and definition. Admin bypass per SET-BR-007.
    /// </summary>
    private void EnsureReadOnlyGuard(TSetting? entity, SettingDefinition? definition, string key)
    {
        var isReadOnly = entity?.IsReadOnly == true || definition?.IsReadOnly == true;
        if (!isReadOnly) return;

        if (_scope.IsAdmin) return; // Admin bypass (SET-BR-007)

        throw new BadRequestException(SettingErrorCode.ReadOnly, $"Setting '{key}' is read-only and cannot be modified.");
    }

    // ───────────────────── Cache ─────────────────────

    private CacheParam CreateGroupCacheParam(Guid tenantId, Guid? orgId, string group) =>
        CacheParam.Create(CacheItemName)
            .WithParam("tenantId", tenantId.ToString())
            .WithParam("orgId", orgId?.ToString() ?? "null")
            .WithParam("group", $"{group}:persisted");

    private async Task<List<SettingModel>> GetPersistedGroupAsync(
        Guid tenantId,
        Guid? orgId,
        string canonicalGroup,
        CancellationToken cancellationToken)
    {
        var cacheParam = CreateGroupCacheParam(tenantId, orgId, canonicalGroup);
        var persisted = await _cache.GetOrSetAsync(
            cacheParam,
            async ct =>
            {
                var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TSetting>>(ct).ConfigureAwait(false);
                var entities = await repo
                    .ListAsync(x => x.TenantId == tenantId && x.OrgId == orgId && x.Group == canonicalGroup, ct)
                    .ConfigureAwait(false);
                return entities
                    .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(ToPersistedModel)
                    .ToList();
            },
            cancellationToken).ConfigureAwait(false);

        return persisted ?? [];
    }

    private Task InvalidateGroupCacheAsync(Guid tenantId, Guid? orgId, string group, CancellationToken cancellationToken) =>
        _cache.RemoveAsync(CreateGroupCacheParam(tenantId, orgId, group), cancellationToken);

    // ───────────────────── Helpers ─────────────────────

    private static TSetting CreateEntity() =>
        (TSetting)RuntimeHelpers.GetUninitializedObject(typeof(TSetting));

    private string ResolveCanonicalKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return _registry.GetSetting(key)?.Key ?? key;
    }

    private static string RequireGroup(string? group) =>
        string.IsNullOrWhiteSpace(group)
            ? throw new BadRequestException(SettingErrorCode.GroupRequired)
            : group.Trim();

    private string ResolveCanonicalGroup(string group)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(group);
        return _registry.GetGroup(group)?.Name ?? group;
    }

    private static void ApplyDefinitionMetadata(TSetting entity, SettingDefinition definition)
    {
        entity.Group = definition.Group;
        entity.Key = definition.Key;
        entity.Name = definition.Name;
        entity.Type = definition.Type;
        entity.Options = definition.Options;
        entity.Description = definition.Description;
        entity.IsReadOnly = definition.IsReadOnly;
    }

    private static bool IsSecretDefinition(SettingDefinition? definition) =>
        definition?.IsEncrypted == true
        || string.Equals(definition?.Type, SettingValueTypes.Password, StringComparison.OrdinalIgnoreCase);

    private static void EnsureSecretCanPersist(SettingDefinition definition, string plaintext)
    {
        if (!IsSecretDefinition(definition)) return;
        if (string.IsNullOrWhiteSpace(plaintext))
        {
            throw new BadRequestException(
                SettingErrorCode.InvalidValue,
                $"Setting '{definition.Key}' is a secret and cannot be saved with an empty value.");
        }
    }

    private string PersistValue(string plaintext, SettingDefinition definition) =>
        IsSecretDefinition(definition) ? Encrypt(plaintext) : plaintext;

    private static SettingModel ToPersistedModel(TSetting entity) =>
        new()
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            OrgId = entity.OrgId,
            Group = entity.Group,
            Key = entity.Key,
            Name = entity.Name,
            Value = entity.Value ?? string.Empty,
            Type = entity.Type,
            Options = entity.Options,
            Description = entity.Description,
            IsReadOnly = entity.IsReadOnly,
        };

    private SettingModel ToPlaintextModel(SettingModel persisted, SettingDefinition? definition = null)
    {
        definition ??= _registry.GetSetting(persisted.Key);
        var value = persisted.Value;

        if (IsSecretDefinition(definition) || AesGcmStringEncryptionHelper.IsEncryptedPayload(value))
            value = Decrypt(value);

        return new SettingModel
        {
            Id = persisted.Id,
            TenantId = persisted.TenantId,
            OrgId = persisted.OrgId,
            Group = persisted.Group,
            Key = persisted.Key,
            Name = persisted.Name,
            Value = value,
            Type = persisted.Type,
            Options = persisted.Options,
            Description = persisted.Description,
            IsReadOnly = persisted.IsReadOnly,
        };
    }

    private static SettingFormItemModel BuildFormItem(
        SettingDefinition definition, string value, bool isPersisted, string? inheritedFrom) =>
        new()
        {
            Group = definition.Group,
            Key = definition.Key,
            Name = definition.Name,
            Type = definition.Type,
            Options = definition.Options,
            Description = definition.Description,
            DefaultValue = definition.DefaultValue,
            IsReadOnly = definition.IsReadOnly,
            IsEncrypted = definition.IsEncrypted,
            Value = value,
            IsPersisted = isPersisted,
            InheritedFrom = inheritedFrom,
        };

    private string Encrypt(string plaintext)
    {
        try
        {
            return AesGcmStringEncryptionHelper.Encrypt(plaintext, _encryptionOptions.DataEncryptionKey!);
        }
        catch (InvalidOperationException ex)
        {
            throw new BadRequestException(SettingErrorCode.EncryptionKeyInvalid, ex.Message, ex);
        }
    }

    private string Decrypt(string ciphertext)
    {
        try
        {
            return AesGcmStringEncryptionHelper.Decrypt(ciphertext, _encryptionOptions.DataEncryptionKey!);
        }
        catch (InvalidOperationException ex)
        {
            throw new BadRequestException(SettingErrorCode.EncryptionKeyInvalid, ex.Message, ex);
        }
        catch (FormatException ex)
        {
            throw new BadRequestException(SettingErrorCode.EncryptionKeyInvalid, "Encrypted payload is invalid.", ex);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            throw new BadRequestException(SettingErrorCode.EncryptionKeyInvalid, "Encrypted payload is invalid.", ex);
        }
    }

    private SettingModel ToModel(TSetting entity, SettingDefinition? definition = null) =>
        ToPlaintextModel(ToPersistedModel(entity), definition);
}
