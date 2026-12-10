using Platform.Catalog;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace UnitTest.Catalog;

/// <summary>
/// Unit tests for <see cref="CycleValidator"/> cycle detection in intra-group parent chain.
/// </summary>
public sealed class CycleValidatorTests : IDisposable
{
    private readonly InMemoryCatalogDbContext _db = new();
    private readonly CycleValidator _sut;

    public CycleValidatorTests()
    {
        _sut = new CycleValidator(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task NoCycle_NormalParentAssignment_OK()
    {
        var parentId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        _db.SeedItem(new CatalogItemEntity
        {
            Id = parentId,
            GroupCode = "GRP",
            Code = "PARENT",
            Name = "Parent",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = childId,
            GroupCode = "GRP",
            Code = "CHILD",
            Name = "Child",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        // Setting CHILD's parent to PARENT — no cycle
        await _sut.EnsureNoCycleAsync(childId, parentId, "GRP", null, null);
        // No exception = pass
    }

    [Fact]
    public async Task DirectCycle_SelfParent_Rejected()
    {
        var itemId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = itemId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _sut.EnsureNoCycleAsync(itemId, itemId, "GRP", null, null));

        Assert.Equal(CatalogErrorCode.CycleDetected, ex.Code);
    }

    [Fact]
    public async Task IndirectCycle_ABC_Rejected()
    {
        // A -> B -> C, then try to set A's parent = C (cycle: C -> ... -> A -> C)
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();
        var cId = Guid.NewGuid();

        _db.SeedItem(new CatalogItemEntity
        {
            Id = aId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = bId,
            GroupCode = "GRP",
            Code = "B",
            Name = "B",
            IsActive = true,
            ParentInGroupItemId = aId,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = cId,
            GroupCode = "GRP",
            Code = "C",
            Name = "C",
            IsActive = true,
            ParentInGroupItemId = bId,
            CreatedAt = DateTime.UtcNow,
        });

        // Try setting A's parent to C: would create A -> C -> B -> A cycle
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _sut.EnsureNoCycleAsync(aId, cId, "GRP", null, null));

        Assert.Equal(CatalogErrorCode.CycleDetected, ex.Code);
    }

    [Fact]
    public async Task OverrideChangesParent_NoCycle_OK()
    {
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        // System: A, B (parent=A)
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();

        _db.SeedItem(new CatalogItemEntity
        {
            Id = aId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = bId,
            GroupCode = "GRP",
            Code = "B",
            Name = "B",
            IsActive = true,
            ParentInGroupItemId = aId,
            CreatedAt = DateTime.UtcNow,
        });

        // New item C at tenant scope, parent=B — no cycle
        var cId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = cId,
            GroupCode = "GRP",
            Code = "C",
            Name = "C",
            TenantId = tenantId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        await _sut.EnsureNoCycleAsync(cId, bId, "GRP", tenantId, null);
        // No exception = pass
    }

    [Fact]
    public async Task OverrideChangesParent_CreatesCycle_Rejected()
    {
        // CAT-TC-027 / CAT-AC-027
        var tenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        // System: A -> B
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();

        _db.SeedItem(new CatalogItemEntity
        {
            Id = aId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        _db.SeedItem(new CatalogItemEntity
        {
            Id = bId,
            GroupCode = "GRP",
            Code = "B",
            Name = "B",
            IsActive = true,
            ParentInGroupItemId = aId,
            CreatedAt = DateTime.UtcNow,
        });

        // Tenant override of A with parent=B — creates cycle (A -> B -> A)
        var aOverrideId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = aOverrideId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A Override",
            TenantId = tenantId,
            IsActive = true,
            ParentInGroupItemId = bId,
            CreatedAt = DateTime.UtcNow,
        });

        // Now try to verify: A's effective parent is B, B's parent is A (via override)
        // The cycle validator should detect this when checking if setting A's parent to B is valid
        var ex = await Assert.ThrowsAsync<BadRequestException>(() =>
            _sut.EnsureNoCycleAsync(aOverrideId, bId, "GRP", tenantId, null));

        Assert.Equal(CatalogErrorCode.CycleDetected, ex.Code);
    }

    [Fact]
    public async Task NullProposedParent_AlwaysOK()
    {
        var itemId = Guid.NewGuid();
        _db.SeedItem(new CatalogItemEntity
        {
            Id = itemId,
            GroupCode = "GRP",
            Code = "A",
            Name = "A",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        });

        // null parent = removing parent — always valid
        await _sut.EnsureNoCycleAsync(itemId, null, "GRP", null, null);
    }
}
