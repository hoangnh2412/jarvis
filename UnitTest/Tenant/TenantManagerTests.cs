using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Tenants;
using Platform.Tenants.Models;
using Platform.Tenants.Persistence;
using Platform.Tenants.Services;

namespace UnitTest.TenantCatalog;

public class TenantManagerTests
{
    private const string Connection = "Host=tenant-db";

    [Fact]
    public async Task Create_AllowsMissingConnectionString()
    {
        var manager = CreateManager();

        var created = await manager.CreateAsync(new CreateTenantInput
        {
            Code = "vna",
            Name = "VNA",
            ConnectionString = "  ",
        });

        Assert.Equal(string.Empty, created.ConnectionString);
    }

    [Fact]
    public async Task SetConnection_AllowsOnce_ThenConflicts()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(new CreateTenantInput
        {
            Code = "vna",
            Name = "VNA",
        });

        var linked = await manager.SetConnectionStringOnceAsync(created.Id, Connection);
        Assert.Equal(Connection, linked.ConnectionString);

        var error = await Assert.ThrowsAsync<ConflictException>(() =>
            manager.SetConnectionStringOnceAsync(created.Id, "Host=other"));

        Assert.Equal(TenantErrorCode.ConnectionAlreadySet, error.Code);
    }

    [Fact]
    public async Task Create_NormalizesCode_AndStoresParent()
    {
        var manager = CreateManager();
        var parent = await manager.CreateAsync(new CreateTenantInput
        {
            Code = "Minvoice",
            Name = "Minvoice",
            ConnectionString = Connection,
        });

        var child = await manager.CreateAsync(new CreateTenantInput
        {
            Code = " HCM ",
            Name = "Minvoice HCM",
            ConnectionString = Connection,
            ParentId = parent.Id,
        });

        Assert.Equal("hcm", child.Code);
        Assert.Equal(parent.Id, child.ParentId);
        Assert.Equal(Connection, child.ConnectionString);
        Assert.Equal(CatalogLockLevel.None, child.LockLevel);
        Assert.Equal(CatalogLockLevel.None, child.EffectiveLockLevel);
    }

    [Fact]
    public async Task Create_DuplicateCode_Conflicts()
    {
        var manager = CreateManager();
        await manager.CreateAsync(new CreateTenantInput
        {
            Code = "vna",
            Name = "VNA",
            ConnectionString = Connection,
        });

        var error = await Assert.ThrowsAsync<ConflictException>(() => manager.CreateAsync(new CreateTenantInput
        {
            Code = "VNA",
            Name = "Khác",
            ConnectionString = Connection,
        }));

        Assert.Equal(TenantErrorCode.CodeAlreadyExists, error.Code);
    }

    [Fact]
    public async Task SetParent_RejectsCycle()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("minvoice"));
        var hcm = await manager.CreateAsync(Node("hcm", root.Id));

        var error = await Assert.ThrowsAsync<BadRequestException>(() => manager.SetParentAsync(root.Id, hcm.Id));

        Assert.Equal(TenantErrorCode.InvalidParent, error.Code);
    }

    [Fact(DisplayName = "Khoá đọc-ghi chặn đọc connection; khoá ghi thì không (ADR 2026-11-19 D4)")]
    public async Task SetLock_ReadWrite_BlocksConnection()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("vna"));

        var writeLocked = await manager.SetLockAsync(created.Id, CatalogLockLevel.Write);
        Assert.Equal(CatalogLockLevel.Write, writeLocked.LockLevel);
        Assert.Equal(Connection, await manager.GetConnectionStringAsync(created.Id));

        var locked = await manager.SetLockAsync(created.Id, CatalogLockLevel.ReadWrite);

        Assert.Equal(CatalogLockLevel.ReadWrite, locked.LockLevel);
        Assert.Equal(CatalogLockLevel.ReadWrite, locked.EffectiveLockLevel);
        var error = await Assert.ThrowsAsync<ConflictException>(() => manager.GetConnectionStringAsync(created.Id));
        Assert.Equal(TenantErrorCode.Inactive, error.Code);
    }

    [Fact(DisplayName = "Tenant con: mức thật = mức cao nhất trên chuỗi cha; mở khoá cha thì về mức riêng")]
    public async Task EffectiveLock_FollowsParentChain_AndUnlockRestoresOwnLevel()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        var middle = await manager.CreateAsync(Node("middle", root.Id));
        var leaf = await manager.CreateAsync(Node("leaf", middle.Id));
        await manager.SetLockAsync(leaf.Id, CatalogLockLevel.Write);

        await manager.SetLockAsync(root.Id, CatalogLockLevel.ReadWrite);
        var lockedLeaf = await manager.GetByIdAsync(leaf.Id);
        var listed = await manager.ListAsync();

        Assert.Equal(CatalogLockLevel.Write, lockedLeaf!.LockLevel);
        Assert.Equal(CatalogLockLevel.ReadWrite, lockedLeaf.EffectiveLockLevel);
        Assert.All(listed, tenant => Assert.Equal(CatalogLockLevel.ReadWrite, tenant.EffectiveLockLevel));

        await manager.SetLockAsync(root.Id, CatalogLockLevel.None);
        var unlockedLeaf = await manager.GetByIdAsync(leaf.Id);
        var unlockedMiddle = (await manager.ListSubtreeAsync(root.Id)).Single(tenant => tenant.Id == middle.Id);

        Assert.Equal(CatalogLockLevel.Write, unlockedLeaf!.EffectiveLockLevel);
        Assert.Equal(CatalogLockLevel.None, unlockedMiddle.EffectiveLockLevel);
    }

    [Fact(DisplayName = "BR-008: tạo tenant con dưới cha khoá đọc-ghi → 409 ParentInactive")]
    public async Task Create_UnderReadWriteLockedChain_Conflicts()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        var middle = await manager.CreateAsync(Node("middle", root.Id));
        await manager.SetLockAsync(root.Id, CatalogLockLevel.ReadWrite);

        var error = await Assert.ThrowsAsync<ConflictException>(() => manager.CreateAsync(Node("leaf", middle.Id)));
        Assert.Equal(TenantErrorCode.ParentInactive, error.Code);
    }

    [Fact(DisplayName = "BR-008: tạo tenant con dưới cha khoá ghi → 409 ParentInactive")]
    public async Task Create_UnderWriteLockedChain_Conflicts()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        var middle = await manager.CreateAsync(Node("middle", root.Id));
        await manager.SetLockAsync(root.Id, CatalogLockLevel.Write);

        var error = await Assert.ThrowsAsync<ConflictException>(() => manager.CreateAsync(Node("leaf", middle.Id)));
        Assert.Equal(TenantErrorCode.ParentInactive, error.Code);
    }

    [Fact(DisplayName = "Lọc danh sách theo mức khoá riêng")]
    public async Task List_FiltersByOwnLockLevel()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        await manager.CreateAsync(Node("child", root.Id));
        await manager.SetLockAsync(root.Id, CatalogLockLevel.Write);

        var locked = await manager.ListAsync(new ListTenantsQuery { LockLevel = CatalogLockLevel.Write });
        var open = await manager.ListAsync(new ListTenantsQuery { LockLevel = CatalogLockLevel.None });

        Assert.Equal(["root"], locked.Select(tenant => tenant.Code));
        Assert.Equal(["child"], open.Select(tenant => tenant.Code));
        Assert.Equal(CatalogLockLevel.Write, open[0].EffectiveLockLevel);
    }

    [Fact]
    public async Task ListSubtree_IncludesDescendants_ExcludesSiblings()
    {
        var manager = CreateManager();
        var minvoice = await manager.CreateAsync(Node("minvoice"));
        var hcm = await manager.CreateAsync(Node("hcm", minvoice.Id));
        await manager.CreateAsync(Node("hn", minvoice.Id));
        await manager.CreateAsync(Node("epay"));
        var agent = await manager.CreateAsync(Node("agent", hcm.Id));

        var hcmTree = await manager.ListSubtreeAsync(hcm.Id);
        var codes = hcmTree.Select(tenant => tenant.Code).OrderBy(code => code).ToArray();

        Assert.Equal(["agent", "hcm"], codes);
        Assert.Contains(hcmTree, tenant => tenant.Id == agent.Id);
        Assert.All(hcmTree, tenant => Assert.Null(tenant.ConnectionString));
    }

    [Fact]
    public async Task List_OmitsConnectionString()
    {
        var manager = CreateManager();
        await manager.CreateAsync(Node("vna"));

        var listed = await manager.ListAsync();

        Assert.Single(listed);
        Assert.Null(listed[0].ConnectionString);
    }

    // ---- AC-001: Tạo tenant gốc kèm admin (code + name đúng) ----

    [Fact(DisplayName = "AC-001: tạo tenant → code normalize, tên giữ nguyên, LockLevel=None")]
    public async Task Create_ReturnsCorrectCodeAndName()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(new CreateTenantInput
        {
            Code = " ABC ",
            Name = "Doanh nghiệp ABC",
            ConnectionString = Connection,
        });

        Assert.Equal("abc", created.Code);
        Assert.Equal("Doanh nghiệp ABC", created.Name);
        Assert.Equal(CatalogLockLevel.None, created.LockLevel);
        Assert.Equal(CatalogLockLevel.None, created.EffectiveLockLevel);
        Assert.Null(created.ParentId);
    }

    // ---- AC-003: Mã không đổi sau khi tạo ----

    [Fact(DisplayName = "AC-003: đổi mã tenant → 400 CodeImmutable")]
    public async Task Update_DifferentCode_RejectsAsImmutable()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("abc"));

        var error = await Assert.ThrowsAsync<BadRequestException>(() =>
            manager.UpdateAsync(created.Id, new UpdateTenantInput { Code = "xyz", Name = "Tên mới" }));

        Assert.Equal(TenantErrorCode.CodeImmutable, error.Code);
    }

    [Fact(DisplayName = "AC-003: cập nhật với cùng mã → thành công")]
    public async Task Update_SameCode_Succeeds()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("abc"));

        var updated = await manager.UpdateAsync(created.Id, new UpdateTenantInput { Code = "ABC", Name = "Tên mới" });

        Assert.Equal("abc", updated.Code);
        Assert.Equal("Tên mới", updated.Name);
    }

    [Fact(DisplayName = "AC-003: cập nhật không gửi mã → thành công, mã giữ nguyên")]
    public async Task Update_NoCode_Succeeds()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("abc"));

        var updated = await manager.UpdateAsync(created.Id, new UpdateTenantInput { Name = "Tên mới" });

        Assert.Equal("abc", updated.Code);
        Assert.Equal("Tên mới", updated.Name);
    }

    // ---- AC-004: Tạo tenant con, cha hợp lệ ----

    [Fact(DisplayName = "AC-004: tạo tenant con → cha đúng, kèm LockLevel=None")]
    public async Task Create_WithValidParent_SetsParent()
    {
        var manager = CreateManager();
        var parent = await manager.CreateAsync(Node("parent"));
        var child = await manager.CreateAsync(Node("child", parent.Id));

        Assert.Equal(parent.Id, child.ParentId);
        Assert.Equal(CatalogLockLevel.None, child.LockLevel);
    }

    // ---- AC-015: Khoá ghi ----

    [Fact(DisplayName = "AC-015: khoá ghi → LockLevel=Write, EffectiveLockLevel=Write")]
    public async Task SetLock_Write_SetsWriteLevel()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("vna"));
        var locked = await manager.SetLockAsync(created.Id, CatalogLockLevel.Write);

        Assert.Equal(CatalogLockLevel.Write, locked.LockLevel);
        Assert.Equal(CatalogLockLevel.Write, locked.EffectiveLockLevel);
    }

    // ---- AC-016: Khoá hẳn ----

    [Fact(DisplayName = "AC-016: khoá hẳn → LockLevel=ReadWrite, EffectiveLockLevel=ReadWrite")]
    public async Task SetLock_ReadWrite_SetsReadWriteLevel()
    {
        var manager = CreateManager();
        var created = await manager.CreateAsync(Node("vna"));
        var locked = await manager.SetLockAsync(created.Id, CatalogLockLevel.ReadWrite);

        Assert.Equal(CatalogLockLevel.ReadWrite, locked.LockLevel);
        Assert.Equal(CatalogLockLevel.ReadWrite, locked.EffectiveLockLevel);
    }

    // ---- AC-017: Không xoá tenant ----

    [Fact(DisplayName = "AC-017: ITenantManager không có phương thức Delete")]
    public void NoDeleteMethod()
    {
        var methods = typeof(ITenantManager).GetMethods();
        Assert.DoesNotContain(methods, method => method.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(methods, method => method.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
    }

    // ---- AC-018: Khoá lan xuống tenant con ----

    [Fact(DisplayName = "AC-018: khoá ghi cha → con bị khoá ghi (EffectiveLockLevel)")]
    public async Task Lock_Write_CascadesToChildren()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        var child = await manager.CreateAsync(Node("child", root.Id));
        var grandchild = await manager.CreateAsync(Node("grandchild", child.Id));

        await manager.SetLockAsync(root.Id, CatalogLockLevel.Write);

        var childState = await manager.GetByIdAsync(child.Id);
        var grandchildState = await manager.GetByIdAsync(grandchild.Id);

        Assert.Equal(CatalogLockLevel.None, childState!.LockLevel);
        Assert.Equal(CatalogLockLevel.Write, childState.EffectiveLockLevel);
        Assert.Equal(CatalogLockLevel.None, grandchildState!.LockLevel);
        Assert.Equal(CatalogLockLevel.Write, grandchildState.EffectiveLockLevel);
    }

    // ---- AC-026: Danh sách hiển thị mã và tên ----

    [Fact(DisplayName = "AC-026/027: danh sách tenant hiển thị mã, tên, cha")]
    public async Task List_ShowsCodeNameParent()
    {
        var manager = CreateManager();
        var root = await manager.CreateAsync(Node("root"));
        await manager.CreateAsync(Node("child", root.Id));

        var list = await manager.ListAsync();

        Assert.All(list, tenant =>
        {
            Assert.False(string.IsNullOrEmpty(tenant.Code));
            Assert.False(string.IsNullOrEmpty(tenant.Name));
        });

        var child = list.Single(tenant => tenant.Code == "child");
        Assert.Equal(root.Id, child.ParentId);
    }

    // ---- AC-028/029: Phạm vi danh sách ----

    [Fact(DisplayName = "AC-028: ListSubtree chỉ trả nhánh con, không trả tenant ngoài")]
    public async Task ListSubtree_OnlyReturnsDescendants()
    {
        var manager = CreateManager();
        var tenantA = await manager.CreateAsync(Node("a"));
        var tenantX = await manager.CreateAsync(Node("x", tenantA.Id));
        var tenantB = await manager.CreateAsync(Node("b"));

        var subtree = await manager.ListSubtreeAsync(tenantA.Id);

        Assert.Contains(subtree, tenant => tenant.Id == tenantA.Id);
        Assert.Contains(subtree, tenant => tenant.Id == tenantX.Id);
        Assert.DoesNotContain(subtree, tenant => tenant.Id == tenantB.Id);
    }

    private static CreateTenantInput Node(string code, Guid? parentId = null) => new()
    {
        Code = code,
        Name = code,
        ConnectionString = Connection,
        ParentId = parentId,
    };

    private static TenantManager<TestTenant> CreateManager() => new(new MemoryTenantStore());

    private sealed class TestTenant : ITenantCatalogEntity
    {
        public Guid Id { get; set; }

        public string Code { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public CatalogLockLevel LockLevel { get; set; }

        public Guid? ParentId { get; set; }

        public string ConnectionString { get; set; } = string.Empty;
    }

    private sealed class MemoryTenantStore : ITenantStore<TestTenant>
    {
        private readonly List<TestTenant> _rows = [];

        public Task<TestTenant?> FindTrackedAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.FirstOrDefault(tenant => tenant.Id == id));

        public Task<TestTenant?> FindByCodeAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.FirstOrDefault(tenant => tenant.Code == code));

        public Task<bool> CodeExistsAsync(string code, Guid? exceptId, CancellationToken cancellationToken) =>
            Task.FromResult(_rows.Any(tenant => tenant.Code == code && tenant.Id != exceptId));

        public Task<IReadOnlyList<TestTenant>> ListAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TestTenant>>(_rows.ToArray());

        public Task AddAsync(TestTenant entity, CancellationToken cancellationToken)
        {
            _rows.Add(entity);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
