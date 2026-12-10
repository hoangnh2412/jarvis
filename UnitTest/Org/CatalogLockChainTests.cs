using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs;
using Platform.Orgs.Events;
using Platform.Orgs.Hooks;
using Platform.Orgs.Models;
using Platform.Orgs.Persistence;
using Platform.Orgs.Services;
using Platform.Tenants;
using Platform.Tenants.Models;
using Platform.Tenants.Persistence;
using Platform.Tenants.Services;
using UnitTest.SignalR;

namespace UnitTest.Org;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D4 (T9): mức khoá thật của org = mức cao nhất trên chuỗi
/// tenant cha → tenant → org cha → org; mở khoá cha thì con về mức riêng.
/// </summary>
public sealed class CatalogLockChainTests
{
    [Theory(DisplayName = "Mức thật = mức cao nhất trên chuỗi tenant cha → tenant → org cha → org")]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.None)]
    [InlineData(CatalogLockLevel.Write, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.Write)]
    [InlineData(CatalogLockLevel.ReadWrite, CatalogLockLevel.Write, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.ReadWrite)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.Write, CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.Write)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.ReadWrite, CatalogLockLevel.Write, CatalogLockLevel.ReadWrite)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.None, CatalogLockLevel.Write, CatalogLockLevel.None, CatalogLockLevel.Write)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.Write, CatalogLockLevel.None, CatalogLockLevel.ReadWrite, CatalogLockLevel.ReadWrite)]
    public async Task Effective_lock_is_highest_level_on_chain(
        CatalogLockLevel parentTenant,
        CatalogLockLevel tenant,
        CatalogLockLevel parentOrg,
        CatalogLockLevel org,
        CatalogLockLevel expected)
    {
        var chain = await Chain.CreateAsync();
        await chain.Tenants.SetLockAsync(chain.ParentTenantId, parentTenant);
        await chain.Tenants.SetLockAsync(chain.TenantId, tenant);
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.ParentOrgId, parentOrg);
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.OrgId, org);

        var single = await chain.Orgs.GetByIdInTenantAsync(chain.TenantId, chain.OrgId);
        var listed = (await chain.Orgs.ListCatalogAsync(tenantId: chain.TenantId)).Single(item => item.Id == chain.OrgId);
        var state = await chain.LockReader.GetAsync(chain.TenantId, chain.OrgId);

        Assert.Equal(org, single!.LockLevel);
        Assert.Equal(expected, single.EffectiveLockLevel);
        Assert.Equal(expected, listed.EffectiveLockLevel);
        Assert.Equal(CatalogLock.Max(parentTenant, tenant), state.Tenant);
        Assert.Equal(CatalogLock.Max(parentOrg, org), state.Org);
        Assert.Equal(expected, state.Effective);
    }

    [Fact(DisplayName = "Mở khoá tenant cha / org cha thì con về mức riêng")]
    public async Task Unlocking_parent_restores_own_level()
    {
        var chain = await Chain.CreateAsync();
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.OrgId, CatalogLockLevel.Write);
        await chain.Tenants.SetLockAsync(chain.ParentTenantId, CatalogLockLevel.ReadWrite);
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.ParentOrgId, CatalogLockLevel.ReadWrite);

        var locked = await chain.Orgs.GetByIdInTenantAsync(chain.TenantId, chain.OrgId);
        Assert.Equal(CatalogLockLevel.ReadWrite, locked!.EffectiveLockLevel);

        await chain.Tenants.SetLockAsync(chain.ParentTenantId, CatalogLockLevel.None);
        var tenantUnlocked = await chain.Orgs.GetByIdInTenantAsync(chain.TenantId, chain.OrgId);
        Assert.Equal(CatalogLockLevel.ReadWrite, tenantUnlocked!.EffectiveLockLevel);

        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.ParentOrgId, CatalogLockLevel.None);
        var orgUnlocked = await chain.Orgs.GetByIdInTenantAsync(chain.TenantId, chain.OrgId);
        var state = await chain.LockReader.GetAsync(chain.TenantId, chain.OrgId);

        Assert.Equal(CatalogLockLevel.Write, orgUnlocked!.LockLevel);
        Assert.Equal(CatalogLockLevel.Write, orgUnlocked.EffectiveLockLevel);
        Assert.Equal(new CatalogLockState(CatalogLockLevel.None, CatalogLockLevel.Write), state);
    }

    [Fact(DisplayName = "Tạo org dưới org cha khoá đọc-ghi → 409 OrgErrorCode.Inactive")]
    public async Task Create_org_under_read_write_locked_org_parent_conflicts()
    {
        var chain = await Chain.CreateAsync();
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.ParentOrgId, CatalogLockLevel.ReadWrite);

        var underOrg = await Assert.ThrowsAsync<ConflictException>(() => chain.Orgs.CreateInTenantAsync(
            chain.TenantId,
            new CreateOrgInput { Code = "child", Name = "Child", ParentId = chain.ParentOrgId }));
        Assert.Equal(OrgErrorCode.Inactive, underOrg.Code);
    }

    [Fact(DisplayName = "BR-008: tạo org dưới tenant khoá đọc-ghi → 409 OrgErrorCode.Inactive")]
    public async Task Create_org_under_read_write_locked_tenant_conflicts()
    {
        var chain = await Chain.CreateAsync();
        await chain.Tenants.SetLockAsync(chain.ParentTenantId, CatalogLockLevel.ReadWrite);

        var error = await Assert.ThrowsAsync<ConflictException>(() => chain.Orgs.CreateInTenantAsync(
            chain.TenantId,
            new CreateOrgInput { Code = "root2", Name = "Root 2" }));
        Assert.Equal(OrgErrorCode.Inactive, error.Code);
    }

    [Fact(DisplayName = "BR-008: tạo org dưới tenant khoá ghi → 409 OrgErrorCode.Inactive")]
    public async Task Create_org_under_write_locked_tenant_conflicts()
    {
        var chain = await Chain.CreateAsync();
        await chain.Tenants.SetLockAsync(chain.ParentTenantId, CatalogLockLevel.Write);

        var error = await Assert.ThrowsAsync<ConflictException>(() => chain.Orgs.CreateInTenantAsync(
            chain.TenantId,
            new CreateOrgInput { Code = "root2", Name = "Root 2" }));
        Assert.Equal(OrgErrorCode.Inactive, error.Code);
    }

    [Fact(DisplayName = "Lọc org theo mức khoá riêng — mức thật vẫn tính theo cha chưa lọc")]
    public async Task List_filter_uses_own_level_and_keeps_effective_from_parent()
    {
        var chain = await Chain.CreateAsync();
        await chain.Orgs.SetLockInTenantAsync(chain.TenantId, chain.ParentOrgId, CatalogLockLevel.Write);

        var open = await chain.Orgs.ListCatalogAsync(new ListOrgsQuery { LockLevel = CatalogLockLevel.None }, chain.TenantId);

        var item = Assert.Single(open);
        Assert.Equal(chain.OrgId, item.Id);
        Assert.Equal(CatalogLockLevel.Write, item.EffectiveLockLevel);
    }

    /// <summary>Tenant cha → tenant → org cha → org, mọi mức khởi tạo <see cref="CatalogLockLevel.None"/>.</summary>
    private sealed record Chain(
        TenantManager<ChainTenant> Tenants,
        OrgManager<ChainOrg, TestTenantInfo> Orgs,
        OrgCatalogLockReader<ChainOrg> LockReader,
        Guid ParentTenantId,
        Guid TenantId,
        Guid ParentOrgId,
        Guid OrgId)
    {
        public static async Task<Chain> CreateAsync()
        {
            var tenants = new TenantManager<ChainTenant>(new MemoryTenantStore());
            var parentTenant = await tenants.CreateAsync(new CreateTenantInput { Code = "parent", Name = "Parent" });
            var tenant = await tenants.CreateAsync(new CreateTenantInput { Code = "tenant", Name = "Tenant", ParentId = parentTenant.Id });

            var orgStore = new MemoryOrgStore();
            var orgs = new OrgManager<ChainOrg, TestTenantInfo>(
                orgStore,
                new FakeCurrentTenant(tenant.Id),
                new DefaultOrgCatalogHooks<ChainOrg>(),
                new NullOrgCatalogEventPublisher(),
                new SelfOrgTenantVisibility(),
                tenants);
            var parentOrg = await orgs.CreateInTenantAsync(tenant.Id, new CreateOrgInput { Code = "hq", Name = "HQ" });
            var org = await orgs.CreateInTenantAsync(
                tenant.Id,
                new CreateOrgInput { Code = "branch", Name = "Branch", ParentId = parentOrg.Id });

            return new Chain(
                tenants,
                orgs,
                new OrgCatalogLockReader<ChainOrg>(orgStore, tenants),
                parentTenant.Id,
                tenant.Id,
                parentOrg.Id,
                org.Id);
        }
    }

    internal sealed class ChainTenant : ITenantCatalogEntity
    {
        public Guid Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public CatalogLockLevel LockLevel { get; set; }

        public Guid? ParentId { get; set; }

        public string ConnectionString { get; set; } = string.Empty;
    }

    internal sealed class ChainOrg : BaseEntity<Guid>, IOrgManagementEntity
    {
        public Guid TenantId { get; set; }

        public Guid? ParentId { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public CatalogLockLevel LockLevel { get; set; }
    }

    private sealed class MemoryTenantStore : ITenantStore<ChainTenant>
    {
        private readonly List<ChainTenant> _rows = [];

        public Task<ChainTenant?> FindTrackedAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.FirstOrDefault(tenant => tenant.Id == id));

        public Task<ChainTenant?> FindByCodeAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.FirstOrDefault(tenant => tenant.Code == code));

        public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.Any(tenant => tenant.Code == code && tenant.Id != exceptId));

        public Task<IReadOnlyList<ChainTenant>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ChainTenant>>(_rows.ToArray());

        public Task AddAsync(ChainTenant entity, CancellationToken cancellationToken)
        {
            _rows.Add(entity);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MemoryOrgStore : IOrgStore<ChainOrg>
    {
        private readonly List<ChainOrg> _items = [];

        public Task<ChainOrg?> FindTrackedAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(x => x.TenantId == tenantId && x.Id == id));

        public Task<ChainOrg?> FindByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(x => x.TenantId == tenantId && x.Code == code));

        public Task<bool> CodeExistsAsync(Guid tenantId, string code, Guid? exceptId, CancellationToken cancellationToken) =>
            Task.FromResult(_items.Any(x => x.TenantId == tenantId && x.Code == code && x.Id != exceptId));

        public Task<IReadOnlyList<ChainOrg>> ListAsync(
            Guid tenantId,
            CatalogLockLevel? lockLevel,
            string? search,
            CancellationToken cancellationToken) =>
            ListAllAsync(tenantId, lockLevel, search, cancellationToken);

        public Task<ChainOrg?> FindAnyAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<ChainOrg>> ListAllAsync(
            Guid? tenantId,
            CatalogLockLevel? lockLevel,
            string? search,
            CancellationToken cancellationToken)
        {
            IEnumerable<ChainOrg> query = _items;
            if (tenantId is Guid tenant)
                query = query.Where(x => x.TenantId == tenant);
            if (lockLevel is CatalogLockLevel level)
                query = query.Where(x => x.LockLevel == level);

            IReadOnlyList<ChainOrg> items = query.OrderBy(x => x.Code).ToArray();
            return Task.FromResult(items);
        }

        public Task AddAsync(ChainOrg entity, CancellationToken cancellationToken)
        {
            _items.Add(entity);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(ChainOrg entity, CancellationToken cancellationToken)
        {
            _items.RemoveAll(x => x.Id == entity.Id);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
