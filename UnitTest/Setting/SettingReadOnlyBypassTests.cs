using System.Data;
using System.Linq.Expressions;
using Microsoft.Extensions.Options;
using Platform.Caching;
using Platform.Common.Encryption;
using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Setting.Definitions;
using Platform.Modules.Setting.Services;
using UnitTest.ImportExport.Helpers;
using SettingEntity = Platform.Modules.Setting.EntityFramework.Entities.Setting;

namespace UnitTest.Setting;

/// <summary>
/// SET-BR-007 — Mục chỉ đọc: admin bypass, người thường bị chặn.
/// SET-AC-009 (người thường → reject) · SET-AC-026 (admin → thành công).
/// </summary>
public sealed class SettingReadOnlyBypassTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static SettingDefinition ReadOnlyDef() => new("System", "System.Version")
    {
        Name = "System Version",
        IsReadOnly = true,
        DefaultValue = "1.0",
    };

    [Fact(DisplayName = "Người thường sửa mục ReadOnly → BadRequestException (SET-AC-009)")]
    public async Task Normal_user_cannot_update_readonly()
    {
        var store = new SettingFallbackTests.InMemorySettingStore();
        store.Add(TenantA, null, "System", "System.Version", "1.0");

        var manager = CreateManager(store,
            new FixedScope(SettingScopeLevel.Tenant, isAdmin: false),
            TenantA,
            ReadOnlyDef());

        await Assert.ThrowsAsync<BadRequestException>(() => manager.UpdateAsync("System.Version", "2.0"));
    }

    [Fact(DisplayName = "Admin sửa mục ReadOnly → thành công (SET-AC-026)")]
    public async Task Admin_can_update_readonly()
    {
        var store = new SettingFallbackTests.InMemorySettingStore();
        store.Add(TenantA, null, "System", "System.Version", "1.0");

        var manager = CreateManager(store,
            new FixedScope(SettingScopeLevel.Tenant, isAdmin: true),
            TenantA,
            ReadOnlyDef());

        var result = await manager.UpdateAsync("System.Version", "2.0");

        Assert.NotNull(result);
        Assert.Equal("System.Version", result.Key);
    }

    [Fact(DisplayName = "Người thường xoá mục ReadOnly → BadRequestException (SET-AC-022)")]
    public async Task Normal_user_cannot_delete_readonly()
    {
        var store = new SettingFallbackTests.InMemorySettingStore();
        store.Add(TenantA, null, "System", "System.Version", "1.0");

        var manager = CreateManager(store,
            new FixedScope(SettingScopeLevel.Tenant, isAdmin: false),
            TenantA,
            ReadOnlyDef());

        await Assert.ThrowsAsync<BadRequestException>(() => manager.DeleteAsync("System.Version"));
    }

    // ─────────────────── Helpers ───────────────────

    private static SettingManager<SettingEntity, SettingFallbackTests.InMemoryUnitOfWork, TestTenantIdentity> CreateManager(
        SettingFallbackTests.InMemorySettingStore store,
        ISettingScope scope,
        Guid? tenantId,
        params SettingDefinition[] definitions)
    {
        var tenant = new StubCurrentTenant();
        tenant.SetTenantId(tenantId);

        var providers = definitions.Length > 0
            ? new ISettingDefinitionProvider[] { new InlineProvider(definitions) }
            : Array.Empty<ISettingDefinitionProvider>();
        var registry = new SettingDefinitionRegistry(providers);

        var cache = new PassThroughCache();
        var unitOfWork = new SettingFallbackTests.InMemoryUnitOfWork(store);

        return new SettingManager<SettingEntity, SettingFallbackTests.InMemoryUnitOfWork, TestTenantIdentity>(
            unitOfWork, tenant, registry, cache, Options.Create(new EncryptionOptions()), scope);
    }

    private sealed class FixedScope(SettingScopeLevel level, Guid? orgId = null, bool isAdmin = false) : ISettingScope
    {
        public SettingScopeLevel Level { get; } = level;
        public Guid? OrgId { get; } = orgId;
        public bool IsAdmin { get; } = isAdmin;
    }

    private sealed class PassThroughCache : ICacheService
    {
        public Task<T?> GetAsync<T>(CacheParam param, CancellationToken cancellationToken = default) => Task.FromResult<T?>(default);
        public Task<CacheValue<T>> TryGetAsync<T>(CacheParam param, CancellationToken cancellationToken = default) => Task.FromResult(CacheValue<T>.Miss());
        public async Task<T?> GetOrSetAsync<T>(CacheParam param, Func<CancellationToken, Task<T>> query, CancellationToken cancellationToken = default) => await query(cancellationToken);
        public Task SetAsync<T>(CacheParam param, T data, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RemoveAsync(CacheParam param, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InlineProvider(SettingDefinition[] definitions) : ISettingDefinitionProvider
    {
        public void Define(ISettingDefinitionContext context)
        {
            foreach (var def in definitions)
                context.AddSetting(def.Group, def.Key, d =>
                {
                    d.Name = def.Name;
                    d.Type = def.Type;
                    d.DefaultValue = def.DefaultValue;
                    d.IsReadOnly = def.IsReadOnly;
                    d.IsEncrypted = def.IsEncrypted;
                });
        }
    }
}
