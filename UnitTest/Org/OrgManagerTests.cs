using Moq;
using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs;
using Platform.Orgs.Hooks;
using Platform.Orgs.Models;
using Platform.Orgs.Persistence;
using Platform.Orgs.Mapping;
using Platform.Orgs.Abstractions.Events;
using Platform.Orgs.Events;
using Platform.Orgs.Services;
using Platform.Tenants.Models;
using Platform.Tenants.Services;
using UnitTest.SignalR;

namespace UnitTest.Org;

public class OrgManagerTests
{
    private static readonly Guid TenantX = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid TenantY = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public async Task Create_PersistsTenantFromAmbient_AndHostColumnViaPrepareHook()
    {
        var fixture = CreateFixture(TenantX);

        var created = await fixture.Manager.CreateAsync(new HostCreateOrgInput
        {
            Code = " acme ",
            Name = "Acme",
            TaxCode = "0101234567",
        });

        Assert.Equal(TenantX, created.TenantId);
        Assert.Equal("acme", created.Code);
        Assert.Equal(CatalogLockLevel.None, created.LockLevel);
        Assert.Equal(CatalogLockLevel.None, created.EffectiveLockLevel);

        var stored = fixture.Store.Find(created.Id);
        Assert.NotNull(stored);
        Assert.Equal("0101234567", stored.TaxCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyAmbientTenant()
    {
        var fixture = CreateFixture(TenantX);
        await fixture.Manager.CreateAsync(new HostCreateOrgInput { Code = "A", Name = "Alpha" });
        fixture.Store.Seed(new HostOrg
        {
            Id = Guid.NewGuid(),
            TenantId = TenantY,
            Code = "C",
            Name = "Charlie",
        });

        var listed = await fixture.Manager.ListAsync();

        Assert.Single(listed);
        Assert.Equal("a", listed[0].Code);
        Assert.Equal(TenantX, listed[0].TenantId);
    }

    [Fact]
    public async Task Validate_RejectsReadWriteLocked_AndOrgOutsideTenant()
    {
        var fixture = CreateFixture(TenantX);
        var created = await fixture.Manager.CreateAsync(new HostCreateOrgInput { Code = "A", Name = "Alpha" });
        await fixture.Manager.SetLockAsync(created.Id, CatalogLockLevel.Write);
        await fixture.Catalog.ValidateForAssignmentAsync(created.Id, TenantX);

        await fixture.Manager.SetLockAsync(created.Id, CatalogLockLevel.ReadWrite);

        var inactive = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Catalog.ValidateForAssignmentAsync(created.Id, TenantX));
        Assert.Equal(OrgErrorCode.Inactive, inactive.Code);

        var otherTenant = await Assert.ThrowsAsync<NotFoundException>(() =>
            fixture.Catalog.ValidateForAssignmentAsync(created.Id, TenantY));
        Assert.Equal(OrgErrorCode.NotFound, otherTenant.Code);
    }

    [Fact]
    public async Task CatalogReader_ReturnsHostFieldsViaMapper()
    {
        var fixture = CreateFixture(TenantX);
        var created = await fixture.Manager.CreateAsync(new HostCreateOrgInput
        {
            Code = "acme",
            Name = "Acme",
            TaxCode = "0101234567",
        });

        var reader = new OrgCatalogReader<HostOrg, TestTenantInfo, HostOrgDetail>(
            fixture.Store,
            new FakeCurrentTenant(TenantX),
            new HostOrgReadMapper());

        var detail = await reader.GetByIdAsync(created.Id);
        Assert.NotNull(detail);
        Assert.Equal("0101234567", detail.TaxCode);
        Assert.Equal("acme", detail.Code);
    }

    [Fact]
    public async Task Create_DuplicateCodeInTenant_Conflicts()
    {
        var fixture = CreateFixture(TenantX);
        await fixture.Manager.CreateAsync(new HostCreateOrgInput { Code = "A", Name = "Alpha" });

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.Manager.CreateAsync(new HostCreateOrgInput { Code = "a", Name = "Other" }));

        Assert.Equal(OrgErrorCode.CodeAlreadyExists, error.Code);
    }

    [Fact]
    public async Task Update_PublishesDiff_AfterSuccessHook()
    {
        var hooks = new RecordingHooks();
        var publisher = new RecordingPublisher(hooks);
        var manager = CreateManager(
            new MemoryOrgStore(),
            new FakeCurrentTenant(TenantX),
            hooks,
            publisher,
            new SelfOrgTenantVisibility());
        var created = await manager.CreateAsync(new HostCreateOrgInput { Code = "acme", Name = "Acme" });

        await manager.UpdateAsync(created.Id, new UpdateOrgInput { Code = "acme", Name = "Acme 2" });

        var updated = Assert.IsType<OrgUpdatedEvent>(Assert.Single(publisher.Events.Where(e => e is OrgUpdatedEvent)));
        Assert.True(hooks.SuccessUpdateCount >= 1);
        Assert.Contains(updated.Changes, change => change.Name == "Name" && change.After == "Acme 2");
        Assert.DoesNotContain(updated.Changes, change => change.Name == "Code");
    }

    [Fact(DisplayName = "Mã Org không đổi sau khi tạo — đổi Code → 400 98309 (nhất quán với Tenant BR-001)")]
    public async Task Update_DifferentCode_RejectsAsImmutable()
    {
        var manager = CreateManager(
            new MemoryOrgStore(),
            new FakeCurrentTenant(TenantX),
            new HostOrgHooks(),
            new NullOrgCatalogEventPublisher(),
            new SelfOrgTenantVisibility());
        var created = await manager.CreateAsync(new HostCreateOrgInput { Code = "acme", Name = "Acme" });

        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            manager.UpdateAsync(created.Id, new UpdateOrgInput { Code = "acme-2", Name = "Acme" }));

        Assert.Equal(OrgErrorCode.CodeImmutable, error.Code);
    }

    [Fact]
    public async Task SetLock_PublishesLockLevelDiff()
    {
        var hooks = new RecordingHooks();
        var publisher = new RecordingPublisher(hooks);
        var manager = CreateManager(
            new MemoryOrgStore(),
            new FakeCurrentTenant(TenantX),
            hooks,
            publisher,
            new SelfOrgTenantVisibility());
        var created = await manager.CreateAsync(new HostCreateOrgInput { Code = "acme", Name = "Acme" });

        var locked = await manager.SetLockAsync(created.Id, CatalogLockLevel.ReadWrite);

        var updated = publisher.Events.OfType<OrgUpdatedEvent>().Single();
        Assert.Contains(updated.Changes, change =>
            change.Name == "LockLevel" && change.Before == "None" && change.After == "ReadWrite");
        Assert.Equal(CatalogLockLevel.ReadWrite, locked.LockLevel);
    }

    [Fact]
    public async Task Delete_DoesNotRemoveOrEmit()
    {
        var hooks = new RecordingHooks();
        var publisher = new RecordingPublisher(hooks);
        var store = new MemoryOrgStore();
        var manager = CreateManager(
            store,
            new FakeCurrentTenant(TenantX),
            hooks,
            publisher,
            new SelfOrgTenantVisibility());
        var created = await manager.CreateAsync(new HostCreateOrgInput { Code = "acme", Name = "Acme" });

        var error = await Assert.ThrowsAsync<ConflictException>(() => manager.DeleteAsync(created.Id));

        Assert.Equal(OrgErrorCode.HardDeleteDisabled, error.Code);
        Assert.NotNull(store.Find(created.Id));
        Assert.DoesNotContain(publisher.Events, e => e is OrgDeletedEvent);
    }

    private static OrgManager<HostOrg, TestTenantInfo> CreateManager(
        MemoryOrgStore store,
        FakeCurrentTenant currentTenant,
        HostOrgHooks hooks,
        IOrgCatalogEventPublisher publisher,
        SelfOrgTenantVisibility visibility) =>
        new(store, currentTenant, hooks, publisher, visibility, UnlockedTenants());

    /// <summary>Catalog tenant không có bản ghi ⇒ tenant không khoá.</summary>
    private static ITenantManager UnlockedTenants()
    {
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => new TenantDescriptor { Id = id, Code = "T", Name = "T" });
        tenants.Setup(manager => manager.ListAsync(It.IsAny<ListTenantsQuery?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        return tenants.Object;
    }

    [Fact(DisplayName = "Platform tạo org cho tenant không có trong catalog → 404 98401, không ghi (D3)")]
    public async Task CreateInTenant_UnknownTenant_IsRejectedBeforeWrite()
    {
        var store = new MemoryOrgStore();
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantDescriptor?)null);
        var manager = new OrgManager<HostOrg, TestTenantInfo>(
            store,
            new FakeCurrentTenant(TenantX),
            new HostOrgHooks(),
            new NullOrgCatalogEventPublisher(),
            new SelfOrgTenantVisibility(),
            tenants.Object);

        var error = await Assert.ThrowsAsync<NotFoundException>(() =>
            manager.CreateInTenantAsync(Guid.NewGuid(), new HostCreateOrgInput { Code = "acme", Name = "Acme" }));

        Assert.Equal(Platform.Tenants.TenantErrorCode.NotFound, error.Code);
        Assert.Empty(await store.ListAllAsync(null, null, null, CancellationToken.None));
    }

    [Fact(DisplayName = "Catalog Platform: một lần đọc thấy org mọi tenant, lọc được theo tenant, tìm theo Id không cần tenant; khoá tenant lan xuống org (D3, D4)")]
    public async Task Catalog_ListsAcrossTenants_FiltersByTenant_AndFindsById()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var catalog = new[]
        {
            new TenantDescriptor { Id = tenantA, Code = "A", Name = "A" },
            new TenantDescriptor { Id = tenantB, Code = "B", Name = "B" },
        };
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => catalog.FirstOrDefault(tenant => tenant.Id == id));
        tenants.Setup(manager => manager.ListAsync(It.IsAny<ListTenantsQuery?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalog);
        var manager = new OrgManager<HostOrg, TestTenantInfo>(
            new MemoryOrgStore(),
            new FakeCurrentTenant(TenantX),
            new HostOrgHooks(),
            new NullOrgCatalogEventPublisher(),
            new SelfOrgTenantVisibility(),
            tenants.Object);
        var orgA = await manager.CreateInTenantAsync(tenantA, new HostCreateOrgInput { Code = "a1", Name = "A1" });
        var orgB = await manager.CreateInTenantAsync(tenantB, new HostCreateOrgInput { Code = "b1", Name = "B1" });
        catalog[0] = new TenantDescriptor { Id = tenantA, Code = "A", Name = "A", EffectiveLockLevel = CatalogLockLevel.ReadWrite };

        var all = await manager.ListCatalogAsync();
        var onlyA = await manager.ListCatalogAsync(tenantId: tenantA);
        var byId = await manager.GetCatalogByIdAsync(orgA.Id);

        Assert.Equal(2, all.Count);
        Assert.Equal(CatalogLockLevel.ReadWrite, all.Single(org => org.Id == orgA.Id).EffectiveLockLevel);
        Assert.Equal(CatalogLockLevel.None, all.Single(org => org.Id == orgB.Id).EffectiveLockLevel);
        Assert.Equal([tenantA], onlyA.Select(org => org.TenantId).ToArray());
        Assert.Equal(CatalogLockLevel.ReadWrite, onlyA[0].EffectiveLockLevel);
        Assert.Equal(tenantA, byId?.TenantId);
        Assert.Equal(CatalogLockLevel.ReadWrite, byId?.EffectiveLockLevel);
        Assert.Null(await manager.GetCatalogByIdAsync(Guid.NewGuid()));
    }

    private static Fixture CreateFixture(Guid tenantId)
    {
        var store = new MemoryOrgStore();
        var manager = CreateManager(
            store,
            new FakeCurrentTenant(tenantId),
            new HostOrgHooks(),
            new NullOrgCatalogEventPublisher(),
            new SelfOrgTenantVisibility());
        return new Fixture(store, manager, new OrgCatalog<HostOrg>(store, UnlockedTenants()));
    }

    private sealed record Fixture(MemoryOrgStore Store, OrgManager<HostOrg, TestTenantInfo> Manager, OrgCatalog<HostOrg> Catalog);

    private sealed class RecordingHooks : HostOrgHooks
    {
        public int SuccessUpdateCount { get; private set; }

        public override Task SuccessUpdateAsync(
            OrgCatalogUpdateHookContext<HostOrg> context,
            CancellationToken cancellationToken = default)
        {
            SuccessUpdateCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingPublisher(RecordingHooks hooks) : IOrgCatalogEventPublisher
    {
        public List<OrgCatalogEventBase> Events { get; } = [];

        public Task PublishAsync(OrgCatalogEventBase @event, CancellationToken cancellationToken = default)
        {
            if (@event is OrgUpdatedEvent)
                Assert.True(hooks.SuccessUpdateCount > 0);
            Events.Add(@event);
            return Task.CompletedTask;
        }
    }

    private sealed class HostOrg : BaseEntity<Guid>, IOrgManagementEntity
    {
        public Guid TenantId { get; set; }

        public Guid? ParentId { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public CatalogLockLevel LockLevel { get; set; }

        public string? TaxCode { get; set; }
    }

    private sealed class HostCreateOrgInput : CreateOrgInput
    {
        public string? TaxCode { get; set; }
    }

    private sealed class HostOrgDetail
    {
        public Guid Id { get; init; }

        public Guid TenantId { get; init; }

        public string Code { get; init; } = string.Empty;

        public string Name { get; init; } = string.Empty;

        public CatalogLockLevel LockLevel { get; init; }

        public string? TaxCode { get; init; }
    }

    private sealed class HostOrgReadMapper : IOrgCatalogReadMapper<HostOrg, HostOrgDetail>
    {
        public HostOrgDetail Map(HostOrg entity) =>
            new()
            {
                Id = entity.Id,
                TenantId = entity.TenantId,
                Code = entity.Code,
                Name = entity.Name,
                LockLevel = entity.LockLevel,
                TaxCode = entity.TaxCode,
            };
    }

    private class HostOrgHooks : DefaultOrgCatalogHooks<HostOrg>
    {
        public override Task PrepareCreateAsync(
            OrgCatalogCreateHookContext<HostOrg> context,
            CancellationToken cancellationToken = default)
        {
            if (context.Input is HostCreateOrgInput host)
                context.Entity.TaxCode = host.TaxCode;

            return Task.CompletedTask;
        }
    }

    private sealed class MemoryOrgStore : IOrgStore<HostOrg>
    {
        private readonly List<HostOrg> _items = [];

        public HostOrg? Find(Guid id) => _items.FirstOrDefault(x => x.Id == id);

        public void Seed(HostOrg entity) => _items.Add(entity);

        public Task<HostOrg?> FindTrackedAsync(Guid tenantId, Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(x => x.TenantId == tenantId && x.Id == id));

        public Task<HostOrg?> FindByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken)
        {
            var match = _items.FirstOrDefault(x =>
                x.TenantId == tenantId && x.Code == code);
            return Task.FromResult(match);
        }

        public Task<bool> CodeExistsAsync(Guid tenantId, string code, Guid? exceptId, CancellationToken cancellationToken)
        {
            var exists = _items.Any(x =>
                x.TenantId == tenantId
                && x.Code == code
                && (exceptId == null || x.Id != exceptId));
            return Task.FromResult(exists);
        }

        public Task<IReadOnlyList<HostOrg>> ListAsync(
            Guid tenantId,
            CatalogLockLevel? lockLevel,
            string? search,
            CancellationToken cancellationToken)
        {
            IEnumerable<HostOrg> query = _items.Where(x => x.TenantId == tenantId);
            if (lockLevel is CatalogLockLevel level)
                query = query.Where(x => x.LockLevel == level);

            IReadOnlyList<HostOrg> items = query.OrderBy(x => x.Code).ToArray();
            return Task.FromResult(items);
        }

        public Task<HostOrg?> FindAnyAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_items.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<HostOrg>> ListAllAsync(
            Guid? tenantId,
            CatalogLockLevel? lockLevel,
            string? search,
            CancellationToken cancellationToken)
        {
            IEnumerable<HostOrg> query = _items;
            if (tenantId is Guid tenant)
                query = query.Where(x => x.TenantId == tenant);
            if (lockLevel is CatalogLockLevel level)
                query = query.Where(x => x.LockLevel == level);

            IReadOnlyList<HostOrg> items = query.OrderBy(x => x.TenantId).ThenBy(x => x.Code).ToArray();
            return Task.FromResult(items);
        }

        public Task AddAsync(HostOrg entity, CancellationToken cancellationToken)
        {
            _items.Add(entity);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(HostOrg entity, CancellationToken cancellationToken)
        {
            _items.RemoveAll(x => x.Id == entity.Id);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
