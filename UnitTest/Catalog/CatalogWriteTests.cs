using Platform.Catalog;
using Platform.Catalog.Contracts;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace UnitTest.Catalog;

/// <summary>
/// Unit tests for <see cref="CatalogWriteService"/> CRUD, override, revert, hide operations.
/// </summary>
public sealed class CatalogWriteTests : IDisposable
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OrgId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly InMemoryCatalogDbContext _db = new();
    private readonly CatalogWriteService _sut;

    public CatalogWriteTests()
    {
        var cycleValidator = new CycleValidator(_db);
        var usageGuard = new CatalogUsageGuard(Array.Empty<ICatalogUsageChecker>());
        _sut = new CatalogWriteService(_db, cycleValidator, usageGuard);
    }

    public void Dispose() => _db.Dispose();

    // ---- Group CRUD ----

    [Fact]
    public async Task CreateGroup_Success_ReturnsEntity()
    {
        var result = await _sut.CreateGroupAsync(new CreateCatalogGroupInput
        {
            Code = "TEST_GRP",
            Name = "Test Group",
        });

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("TEST_GRP", result.Code);
        Assert.Equal("Test Group", result.Name);
    }

    [Fact]
    public async Task CreateGroup_DuplicateCode_ThrowsConflict()
    {
        await _sut.CreateGroupAsync(new CreateCatalogGroupInput
        {
            Code = "DUP",
            Name = "First",
        });
        await _db.SaveChangesAsync(default);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateGroupAsync(new CreateCatalogGroupInput
            {
                Code = "DUP",
                Name = "Second",
            }));

        Assert.Equal(CatalogErrorCode.GroupCodeAlreadyExists, ex.Code);
    }

    [Fact]
    public async Task CreateGroup_DuplicateCodeDifferentScope_Succeeds()
    {
        await _sut.CreateGroupAsync(new CreateCatalogGroupInput
        {
            Code = "SAME",
            Name = "System",
        });

        var tenant = await _sut.CreateGroupAsync(new CreateCatalogGroupInput
        {
            Code = "SAME",
            Name = "Tenant",
            TenantId = TenantId,
        });

        Assert.Equal("SAME", tenant.Code);
        Assert.Equal(TenantId, tenant.TenantId);
    }

    // ---- Item CRUD ----

    [Fact]
    public async Task CreateItem_Success_ReturnsEntity()
    {
        var result = await _sut.CreateItemAsync(new CreateCatalogItemInput
        {
            GroupCode = "GRP",
            Code = "ITEM1",
            Name = "Item One",
        });

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("ITEM1", result.Code);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task CreateItem_DuplicateCode_ThrowsConflict()
    {
        await _sut.CreateItemAsync(new CreateCatalogItemInput
        {
            GroupCode = "GRP",
            Code = "DUP",
            Name = "First",
        });
        await _db.SaveChangesAsync(default);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateItemAsync(new CreateCatalogItemInput
            {
                GroupCode = "GRP",
                Code = "DUP",
                Name = "Second",
            }));

        Assert.Equal(CatalogErrorCode.ItemCodeAlreadyExists, ex.Code);
    }

    // ---- Code immutable (CAT-BR-026) ----

    [Fact]
    public async Task UpdateGroup_CodeImmutable_NameChanges()
    {
        _db.SeedGroup(new CatalogGroupEntity
        {
            Id = Guid.NewGuid(),
            Code = "GRP",
            Name = "Old Name",
            CreatedAt = DateTime.UtcNow,
        });

        var result = await _sut.UpdateGroupAsync(new UpdateCatalogGroupInput
        {
            Code = "GRP",
            Name = "New Name",
            SortOrder = 5,
        });

        Assert.Equal("GRP", result.Code);
        Assert.Equal("New Name", result.Name);
        Assert.Equal(5, result.SortOrder);
    }

    // ---- Delete system item (CAT-BR-032) ----

    [Fact]
    public async Task DeleteItem_SystemItem_ThrowsConflict()
    {
        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "SYS_ITEM",
            Name = "System",
            IsSystem = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.DeleteItemAsync("GRP", "SYS_ITEM", null, null));

        Assert.Equal(CatalogErrorCode.CannotDeleteSystemItem, ex.Code);
    }

    // ---- Delete item in use (CAT-BR-013) ----

    [Fact]
    public async Task DeleteItem_InUse_ThrowsConflict()
    {
        var itemId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = itemId,
            GroupCode = "GRP",
            Code = "USED",
            Name = "Used Item",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        // Create service with a checker that returns true (in use)
        var checker = new StubUsageChecker(itemId);
        var guard = new CatalogUsageGuard(new[] { checker });
        var sut = new CatalogWriteService(_db, new CycleValidator(_db), guard);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            sut.DeleteItemAsync("GRP", "USED", null, null));

        Assert.Equal(CatalogErrorCode.ItemInUse, ex.Code);
    }

    // ---- Delete non-system unused item ----

    [Fact]
    public async Task DeleteItem_NonSystemUnused_SoftDeletes()
    {
        var itemId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = itemId,
            GroupCode = "GRP",
            Code = "DEL_ME",
            Name = "Delete Me",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await _sut.DeleteItemAsync("GRP", "DEL_ME", null, null);

        var item = _db.CatalogItems.Single(i => i.Id == itemId);
        Assert.True(item.IsDeleted);
    }

    // ---- Cannot delete higher scope item (CAT-BR-014) ----

    [Fact]
    public async Task DeleteItem_HigherScopeItem_ThrowsNotFound()
    {
        // System item
        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "SYS_ONLY",
            Name = "System Only",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        // Try delete from Tenant scope (item not found at Tenant scope)
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.DeleteItemAsync("GRP", "SYS_ONLY", TenantId, null));
    }

    // ---- Override creates shadow row ----

    [Fact]
    public async Task OverrideItem_CreatesShadowRow_AtLowerScope()
    {
        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "BASE",
            Name = "Base Name",
            IsActive = true,
            IsSystem = true,
            CreatedAt = DateTime.UtcNow,
        });

        var result = await _sut.OverrideItemAsync(new OverrideCatalogItemInput
        {
            GroupCode = "GRP",
            Code = "BASE",
            TenantId = TenantId,
            Name = "Override Name",
        });

        Assert.Equal("BASE", result.Code);
        Assert.Equal("Override Name", result.Name);
        Assert.Equal(TenantId, result.TenantId);

        // Flush pending Add to the in-memory store so Count sees it
        await _db.SaveChangesAsync(default);

        // Both rows exist
        var count = _db.CatalogItems.Count(i => i.GroupCode == "GRP" && i.Code == "BASE" && !i.IsDeleted);
        Assert.Equal(2, count);
    }

    // ---- Revert override soft-deletes override row ----

    [Fact]
    public async Task RevertOverride_SoftDeletesOverrideRow()
    {
        // System base
        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "REV",
            Name = "Base",
            IsActive = true,
            IsSystem = true,
            CreatedAt = DateTime.UtcNow,
        });

        // Tenant override
        var overrideId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = overrideId,
            GroupCode = "GRP",
            Code = "REV",
            Name = "Override",
            TenantId = TenantId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await _sut.RevertOverrideAsync("GRP", "REV", TenantId, null);

        var overrideRow = _db.CatalogItems.Single(i => i.Id == overrideId);
        Assert.True(overrideRow.IsDeleted);
    }

    // ---- Hide item without children ----

    [Fact]
    public async Task HideItem_NoChildren_Succeeds()
    {
        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "LEAF",
            Name = "Leaf Item",
            IsActive = true,
            IsSystem = true,
            CreatedAt = DateTime.UtcNow,
        });

        await _sut.HideItemAsync("GRP", "LEAF", TenantId, null);

        // Flush pending Add to the in-memory store so Single sees the override
        await _db.SaveChangesAsync(default);

        // Should have created an override with isHidden=true
        var overrideRow = _db.CatalogItems.Single(i =>
            i.GroupCode == "GRP" && i.Code == "LEAF" && i.TenantId == TenantId && !i.IsDeleted);
        Assert.True(overrideRow.IsHidden);
    }

    // ---- Hide item with children (CAT-BR-015) ----

    [Fact]
    public async Task HideItem_WithChildren_ThrowsConflict()
    {
        var parentId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = parentId,
            GroupCode = "GRP",
            Code = "PARENT",
            Name = "Parent",
            IsActive = true,
            IsSystem = true,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP",
            Code = "CHILD",
            Name = "Child",
            IsActive = true,
            IsSystem = true,
            ParentInGroupItemId = parentId,
            CreatedAt = DateTime.UtcNow,
        });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.HideItemAsync("GRP", "PARENT", null, null));

        Assert.Equal(CatalogErrorCode.CannotHideItemWithChildren, ex.Code);
    }

    // ---- Delete system group ----

    [Fact]
    public async Task DeleteGroup_SystemGroup_ThrowsConflict()
    {
        _db.SeedGroup(new CatalogGroupEntity
        {
            Id = Guid.NewGuid(),
            Code = "SYS_GRP",
            Name = "System Group",
            IsSystem = true,
            CreatedAt = DateTime.UtcNow,
        });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.DeleteGroupAsync("SYS_GRP", null, null));

        Assert.Equal(CatalogErrorCode.CannotDeleteSystemGroup, ex.Code);
    }

    // ---- Delete group with items ----

    [Fact]
    public async Task DeleteGroup_HasItems_ThrowsConflict()
    {
        _db.SeedGroup(new CatalogGroupEntity
        {
            Id = Guid.NewGuid(),
            Code = "GRP_DEL",
            Name = "Group",
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = Guid.NewGuid(),
            GroupCode = "GRP_DEL",
            Code = "ITEM",
            Name = "Item",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.DeleteGroupAsync("GRP_DEL", null, null));

        Assert.Equal(CatalogErrorCode.GroupHasItems, ex.Code);
    }

    // ---- Stub ----

    private sealed class StubUsageChecker : ICatalogUsageChecker
    {
        private readonly Guid _inUseId;

        public StubUsageChecker(Guid inUseId) => _inUseId = inUseId;

        public Task<bool> IsInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default)
            => Task.FromResult(catalogItemId == _inUseId);
    }
}
