using Platform.Catalog;
using Platform.Catalog.Contracts;

namespace UnitTest.Catalog;

/// <summary>
/// Unit tests for <see cref="CatalogMergeService"/> merge algorithm across 3 scope tiers.
/// </summary>
public sealed class CatalogMergeTests : IDisposable
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OrgId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private readonly InMemoryCatalogDbContext _db = new();
    private readonly CatalogMergeService _sut;

    public CatalogMergeTests()
    {
        _sut = new CatalogMergeService(_db);
    }

    public void Dispose() => _db.Dispose();

    private static CatalogGroupEntity MakeGroup(
        string code,
        string name,
        Guid? tenantId = null,
        Guid? orgId = null,
        bool isSystem = true,
        string? parentGroupCode = null)
    {
        return new CatalogGroupEntity
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            TenantId = tenantId,
            OrgId = orgId,
            ParentGroupCode = parentGroupCode,
            IsSystem = isSystem,
            CreatedAt = DateTime.UtcNow,
        };
    }

    private static CatalogItemEntity MakeItem(
        Guid id,
        string groupCode,
        string code,
        string name,
        Guid? tenantId = null,
        Guid? orgId = null,
        int sortOrder = 0,
        bool isActive = true,
        bool isHidden = false,
        bool isSystem = true,
        Guid? parentItemId = null,
        Guid? parentInGroupItemId = null,
        string? metadata = null)
    {
        return new CatalogItemEntity
        {
            Id = id,
            GroupCode = groupCode,
            Code = code,
            Name = name,
            TenantId = tenantId,
            OrgId = orgId,
            SortOrder = sortOrder,
            IsActive = isActive,
            IsHidden = isHidden,
            IsSystem = isSystem,
            ParentItemId = parentItemId,
            ParentInGroupItemId = parentInGroupItemId,
            Metadata = metadata,
            CreatedAt = DateTime.UtcNow,
        };
    }

    [Fact]
    public async Task ListEffective_MergesThreeScopes_OrgWinsOnCodeClash()
    {
        var sysGdId = Guid.NewGuid();
        _db.SeedItem(MakeItem(sysGdId, "JOB_POSITION", "GD", "Giam doc"));

        var tenantGdId = Guid.NewGuid();
        _db.SeedItem(MakeItem(tenantGdId, "JOB_POSITION", "GD", "GD chi nhanh",
            tenantId: TenantId, isSystem: false));

        var orgGdId = Guid.NewGuid();
        _db.SeedItem(MakeItem(orgGdId, "JOB_POSITION", "GD", "GD cong ty",
            tenantId: TenantId, orgId: OrgId, isSystem: false));

        var sysNvId = Guid.NewGuid();
        _db.SeedItem(MakeItem(sysNvId, "JOB_POSITION", "NV", "Nhan vien"));

        var tenantOnlyId = Guid.NewGuid();
        _db.SeedItem(MakeItem(tenantOnlyId, "JOB_POSITION", "CUSTOM_T", "Tenant custom",
            tenantId: TenantId, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        Assert.Equal(3, result.Count);

        var gd = result.Single(i => i.Code == "GD");
        Assert.Equal("GD cong ty", gd.Name);
        Assert.Equal(sysGdId, gd.Id);

        var nv = result.Single(i => i.Code == "NV");
        Assert.Equal("Nhan vien", nv.Name);

        var custom = result.Single(i => i.Code == "CUSTOM_T");
        Assert.Equal("Tenant custom", custom.Name);
    }

    [Fact]
    public async Task ListEffective_EffectiveId_IsSystemId_WhenOverrideExists()
    {
        var systemId = Guid.NewGuid();
        _db.SeedItem(MakeItem(systemId, "JOB_POSITION", "GD", "Giam doc"));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "GD Override",
            tenantId: TenantId, orgId: OrgId, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        var gd = result.Single(i => i.Code == "GD");
        Assert.Equal(systemId, gd.Id);
        Assert.Equal("GD Override", gd.Name);
    }

    [Fact]
    public async Task ListEffective_HiddenItems_AreFilteredOut()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "Giam doc"));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "GD hidden",
            tenantId: TenantId, orgId: OrgId, isHidden: true, isSystem: false));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "NV", "Nhan vien"));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        Assert.Single(result);
        Assert.Equal("NV", result[0].Code);
    }

    [Fact]
    public async Task ListEffective_InactiveItems_IncludedWithFlag()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "Giam doc"));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "GD inactive",
            tenantId: TenantId, orgId: OrgId, isActive: false, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        var gd = result.Single(i => i.Code == "GD");
        Assert.False(gd.IsActive);
    }

    [Fact]
    public async Task ListEffective_TenantChildDoesNotSeeParentTenant()
    {
        var parentTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var childTenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "NV", "Nhan vien"));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "CUSTOM_PARENT", "Parent only",
            tenantId: parentTenantId, isSystem: false));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "CUSTOM_CHILD", "Child only",
            tenantId: childTenantId, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", childTenantId, null);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, i => i.Code == "NV");
        Assert.Contains(result, i => i.Code == "CUSTOM_CHILD");
        Assert.DoesNotContain(result, i => i.Code == "CUSTOM_PARENT");
    }

    [Fact]
    public async Task ListEffective_ParentResolution_FromBase_WhenOverrideHasNullParent()
    {
        var tgdId = Guid.NewGuid();
        var gdId = Guid.NewGuid();
        _db.SeedItem(MakeItem(tgdId, "JOB_POSITION", "TGD", "TGD", sortOrder: 1));
        _db.SeedItem(MakeItem(gdId, "JOB_POSITION", "GD", "GD", sortOrder: 2,
            parentInGroupItemId: tgdId));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "GD Override",
            tenantId: TenantId, orgId: OrgId, isSystem: false,
            parentInGroupItemId: null));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        var gd = result.Single(i => i.Code == "GD");
        Assert.NotNull(gd.ParentInGroupItemId);
        Assert.Equal(tgdId, gd.ParentInGroupItemId);
    }

    [Fact]
    public async Task ListEffective_ParentResolution_FromOverride_WhenSet()
    {
        var tgdId = Guid.NewGuid();
        var gdId = Guid.NewGuid();
        var nvId = Guid.NewGuid();
        _db.SeedItem(MakeItem(tgdId, "JOB_POSITION", "TGD", "TGD", sortOrder: 1));
        _db.SeedItem(MakeItem(gdId, "JOB_POSITION", "GD", "GD", sortOrder: 2,
            parentInGroupItemId: tgdId));
        _db.SeedItem(MakeItem(nvId, "JOB_POSITION", "NV", "NV", sortOrder: 3));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "JOB_POSITION", "GD", "GD Override",
            tenantId: TenantId, orgId: OrgId, isSystem: false,
            parentInGroupItemId: nvId));

        var result = await _sut.ListEffectiveItemsAsync("JOB_POSITION", TenantId, OrgId);

        var gd = result.Single(i => i.Code == "GD");
        Assert.Equal(nvId, gd.ParentInGroupItemId);
    }

    [Fact]
    public async Task ListEffective_EffectiveParentIdMapping_MapsOverrideParentToEffectiveId()
    {
        var aSystemId = Guid.NewGuid();
        var bSystemId = Guid.NewGuid();
        _db.SeedItem(MakeItem(aSystemId, "GRP", "A", "ItemA", sortOrder: 1));
        _db.SeedItem(MakeItem(bSystemId, "GRP", "B", "ItemB", sortOrder: 2,
            parentInGroupItemId: aSystemId));

        var aTenantId2 = Guid.NewGuid();
        _db.SeedItem(MakeItem(aTenantId2, "GRP", "A", "ItemA Override",
            tenantId: TenantId, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("GRP", TenantId, null);

        var a = result.Single(i => i.Code == "A");
        Assert.Equal(aSystemId, a.Id);

        var b = result.Single(i => i.Code == "B");
        Assert.Equal(aSystemId, b.ParentInGroupItemId);
    }

    [Fact]
    public async Task ListEffective_EmptyGroup_ReturnsEmpty()
    {
        var result = await _sut.ListEffectiveItemsAsync("NONEXISTENT", TenantId, OrgId);
        Assert.Empty(result);
    }

    [Fact]
    public async Task ListEffective_ResultsAreSorted_BySortOrderThenCode()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "ZZZ", "Last", sortOrder: 2));
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "AAA", "First", sortOrder: 1));
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "BBB", "Also first", sortOrder: 1));

        var result = await _sut.ListEffectiveItemsAsync("GRP", null, null);

        Assert.Equal(3, result.Count);
        Assert.Equal("AAA", result[0].Code);
        Assert.Equal("BBB", result[1].Code);
        Assert.Equal("ZZZ", result[2].Code);
    }

    [Fact]
    public async Task ListEffectiveGroups_MergesGroupScopes_WinnerNameFromHighestPriority()
    {
        _db.SeedGroup(MakeGroup("JOB_TITLE", "Chuc danh"));
        _db.SeedGroup(MakeGroup("JOB_TITLE", "Chuc danh Tenant", tenantId: TenantId, isSystem: false));

        var result = await _sut.ListEffectiveGroupsAsync(TenantId, null);

        var jt = result.Single(g => g.Code == "JOB_TITLE");
        Assert.Equal("Chuc danh Tenant", jt.Name);
        Assert.True(jt.IsSystem);
    }

    [Fact]
    public async Task GetEffectiveItem_FindsByCode_CaseInsensitive()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "ITEM1", "Item One", sortOrder: 1));

        var result = await _sut.GetEffectiveItemAsync("GRP", "item1", null, null);

        Assert.NotNull(result);
        Assert.Equal("ITEM1", result.Code);
    }

    [Fact]
    public async Task GetEffectiveItem_ReturnsNull_WhenNotFound()
    {
        var result = await _sut.GetEffectiveItemAsync("GRP", "NOPE", null, null);
        Assert.Null(result);
    }

    [Fact]
    public async Task ListEffective_DeletedItems_AreExcluded()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "ALIVE", "Alive"));

        var deleted = MakeItem(Guid.NewGuid(), "GRP", "DEAD", "Dead");
        deleted.IsDeleted = true;
        _db.SeedItem(deleted);

        var result = await _sut.ListEffectiveItemsAsync("GRP", null, null);

        Assert.Single(result);
        Assert.Equal("ALIVE", result[0].Code);
    }

    [Fact]
    public async Task ListEffective_IsSystem_ComesFromBaseItem()
    {
        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "A", "SystemA", isSystem: true));

        _db.SeedItem(MakeItem(Guid.NewGuid(), "GRP", "A", "OrgA",
            tenantId: TenantId, orgId: OrgId, isSystem: false));

        var result = await _sut.ListEffectiveItemsAsync("GRP", TenantId, OrgId);
        var a = result.Single(i => i.Code == "A");
        Assert.True(a.IsSystem);
    }
}
