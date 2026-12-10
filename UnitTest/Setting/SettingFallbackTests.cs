using System.Data;
using System.Linq.Expressions;
using Microsoft.Extensions.Options;
using Platform.Caching;
using Platform.Common.Encryption;
using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Services;
using Platform.Modules.Setting.Definitions;
using Platform.Modules.Setting.Services;
using UnitTest.ImportExport.Helpers;
using SettingEntity = Platform.Modules.Setting.EntityFramework.Entities.Setting;

namespace UnitTest.Setting;

/// <summary>
/// SET-BR-015 — Kế thừa phạm vi: Org → Tenant → Platform → default.
/// Tests verify GetAsync fallback chain.
/// </summary>
public sealed class SettingFallbackTests
{
    private static readonly Guid TenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OrgX = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private static SettingDefinition EmailHostDef() => new("Email", "Email.Host") { Name = "Email Host", DefaultValue = "default.smtp.com" };

    [Fact(DisplayName = "Org có giá trị riêng → dùng giá trị Org, không fallback (SET-AC-015)")]
    public async Task Org_has_own_value_returns_org_value()
    {
        var store = new InMemorySettingStore();
        store.Add(PlatformSettingScope.TenantId, null, "Email", "Email.Host", "platform.smtp.com");
        store.Add(TenantA, null, "Email", "Email.Host", "tenant.smtp.com");
        store.Add(TenantA, OrgX, "Email", "Email.Host", "org.smtp.com");

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Org, OrgX), TenantA, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.NotNull(result);
        Assert.Equal("org.smtp.com", result!.Value);
    }

    [Fact(DisplayName = "Org chưa có → kế thừa từ Tenant (SET-AC-016)")]
    public async Task Org_missing_falls_back_to_tenant()
    {
        var store = new InMemorySettingStore();
        store.Add(PlatformSettingScope.TenantId, null, "Email", "Email.Host", "platform.smtp.com");
        store.Add(TenantA, null, "Email", "Email.Host", "tenant.smtp.com");
        // Org has no value

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Org, OrgX), TenantA, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.NotNull(result);
        Assert.Equal("tenant.smtp.com", result!.Value);
    }

    [Fact(DisplayName = "Org + Tenant chưa có → kế thừa từ Platform (SET-AC-016)")]
    public async Task Org_and_tenant_missing_falls_back_to_platform()
    {
        var store = new InMemorySettingStore();
        store.Add(PlatformSettingScope.TenantId, null, "Email", "Email.Host", "platform.smtp.com");
        // Tenant and Org have no value

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Org, OrgX), TenantA, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.NotNull(result);
        Assert.Equal("platform.smtp.com", result!.Value);
    }

    [Fact(DisplayName = "Không có giá trị ở mọi phạm vi → trả null (SET-AC-027)")]
    public async Task No_value_anywhere_returns_null()
    {
        var store = new InMemorySettingStore();
        // No values at any scope

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Org, OrgX), TenantA, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.Null(result);
    }

    [Fact(DisplayName = "Tenant scope: chưa có → kế thừa từ Platform")]
    public async Task Tenant_missing_falls_back_to_platform()
    {
        var store = new InMemorySettingStore();
        store.Add(PlatformSettingScope.TenantId, null, "Email", "Email.Host", "platform.smtp.com");
        // Tenant has no value

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Tenant), TenantA, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.NotNull(result);
        Assert.Equal("platform.smtp.com", result!.Value);
    }

    [Fact(DisplayName = "Platform scope: có giá trị → trả giá trị Platform (SET-AC-017)")]
    public async Task Platform_scope_returns_platform_value()
    {
        var store = new InMemorySettingStore();
        store.Add(PlatformSettingScope.TenantId, null, "Email", "Email.Host", "platform.smtp.com");
        store.Add(TenantA, null, "Email", "Email.Host", "tenant.smtp.com");

        var manager = CreateManager(store, new FixedScope(SettingScopeLevel.Platform), null, EmailHostDef());
        var result = await manager.GetAsync("Email.Host");

        Assert.NotNull(result);
        Assert.Equal("platform.smtp.com", result!.Value);
    }

    // ─────────────────── Helpers ───────────────────

    private static SettingManager<SettingEntity, InMemoryUnitOfWork, TestTenantIdentity> CreateManager(
        InMemorySettingStore store,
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
        var unitOfWork = new InMemoryUnitOfWork(store);

        return new SettingManager<SettingEntity, InMemoryUnitOfWork, TestTenantIdentity>(
            unitOfWork, tenant, registry, cache, Options.Create(new EncryptionOptions()), scope);
    }

    private sealed class FixedScope(SettingScopeLevel level, Guid? orgId = null, bool isAdmin = false) : ISettingScope
    {
        public SettingScopeLevel Level { get; } = level;
        public Guid? OrgId { get; } = orgId;
        public bool IsAdmin { get; } = isAdmin;
    }

    /// <summary>In-memory setting store backing the fake repository.</summary>
    internal sealed class InMemorySettingStore
    {
        private readonly List<SettingEntity> _entities = [];

        public void Add(Guid tenantId, Guid? orgId, string group, string key, string value)
        {
            _entities.Add(new SettingEntity
            {
                Id = Guid.CreateVersion7(),
                TenantId = tenantId,
                OrgId = orgId,
                Group = group,
                Key = key,
                Name = key,
                Value = value,
                Type = "Text",
                IsReadOnly = false,
            });
        }

        public IReadOnlyList<SettingEntity> All => _entities;
    }

    /// <summary>In-memory repository that evaluates LINQ predicates against the store.</summary>
    internal sealed class InMemorySettingRepository : IRepository<SettingEntity>
    {
        private readonly InMemorySettingStore _store;

        public InMemorySettingRepository(InMemorySettingStore store) => _store = store;

        public void SetStorageContext(IStorageContext storageContext) { }

        public Task<ICollection<SettingEntity>> ListAsync(
            Expression<Func<SettingEntity, bool>>? predicate = null,
            CancellationToken cancellationToken = default)
        {
            var query = _store.All.AsQueryable();
            if (predicate is not null) query = query.Where(predicate);
            return Task.FromResult<ICollection<SettingEntity>>(query.ToList());
        }

        public Task<bool> AnyAsync(
            Expression<Func<SettingEntity, bool>>? predicate = null,
            CancellationToken cancellationToken = default)
        {
            var query = _store.All.AsQueryable();
            return Task.FromResult(predicate is not null ? query.Any(predicate) : query.Any());
        }

        public Task<SettingEntity?> GetByIdAsync(
            Expression<Func<SettingEntity, bool>> predicate,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.All.AsQueryable().FirstOrDefault(predicate));

        public Task<SettingEntity> InsertAsync(SettingEntity entity, CancellationToken cancellationToken = default) =>
            Task.FromResult(entity);

        public Task<SettingEntity> UpdateAsync(SettingEntity entity, CancellationToken cancellationToken = default) =>
            Task.FromResult(entity);

        public Task<SettingEntity> DeleteAsync(SettingEntity entity, CancellationToken cancellationToken = default) =>
            Task.FromResult(entity);

        // Not used by SettingManager in these tests:
        public IQueryable<SettingEntity> GetQuery() => _store.All.AsQueryable();
        public Task<int> CountAsync(Expression<Func<SettingEntity, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<(IReadOnlyList<SettingEntity> Items, int TotalCount)> PaginationAsync(PagedListRequest paging, PagedQueryOptions<SettingEntity>? options, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task InsertManyAsync(IEnumerable<SettingEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateManyAsync(IEnumerable<SettingEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteManyAsync(IEnumerable<SettingEntity> entities, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<SettingEntity>> LoadAsync(Expression<Func<SettingEntity, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult<IEnumerable<SettingEntity>>(_store.All.AsQueryable().Where(predicate).ToList());
    }

    /// <summary>UoW that returns in-memory repository and records SwitchDbContext calls.</summary>
    internal sealed class InMemoryUnitOfWork : IUnitOfWork
    {
        private readonly InMemorySettingStore _store;
        public Guid? SwitchedTenant { get; private set; }

        public InMemoryUnitOfWork(InMemorySettingStore store) => _store = store;

        public Task SwitchDbContextAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            SwitchedTenant = tenantId;
            return Task.CompletedTask;
        }

        public Task<TRepository> GetRepositoryAsync<TRepository>(CancellationToken cancellationToken = default)
            where TRepository : IRepository
        {
            var repo = new InMemorySettingRepository(_store);
            return Task.FromResult((TRepository)(object)repo);
        }

        public Task<IStorageContext> GetDbContextAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<TTransaction> BeginTransactionAsync<TTransaction>(IsolationLevel isolation = IsolationLevel.ReadCommitted, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TTransaction> UseTransactionAsync<TTransaction>(IDbTransaction transaction, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>Cache that always misses — forces DB path in every call.</summary>
    private sealed class PassThroughCache : ICacheService
    {
        public Task<T?> GetAsync<T>(CacheParam param, CancellationToken cancellationToken = default) =>
            Task.FromResult<T?>(default);

        public Task<CacheValue<T>> TryGetAsync<T>(CacheParam param, CancellationToken cancellationToken = default) =>
            Task.FromResult(CacheValue<T>.Miss());

        public async Task<T?> GetOrSetAsync<T>(CacheParam param, Func<CancellationToken, Task<T>> query, CancellationToken cancellationToken = default) =>
            await query(cancellationToken);

        public Task SetAsync<T>(CacheParam param, T data, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task RemoveAsync(CacheParam param, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    /// <summary>Inline provider for test definitions.</summary>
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
