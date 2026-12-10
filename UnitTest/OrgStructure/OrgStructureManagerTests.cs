using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.OrgStructure;
using Platform.OrgStructure.Models;
using Platform.OrgStructure.Persistence;
using Platform.OrgStructure.Services;
using Platform.Orgs.Abstractions;

namespace UnitTest.OrgStructureCatalog;

public class OrgStructureManagerTests
{
    [Fact]
    public async Task Preview_DoesNotWrite_ApplyWritesConfirmedRows()
    {
        var store = new MemoryStore();
        var manager = CreateManager(store);
        var preview = manager.PreviewTemplate(OrgStructureLimits.SimpleCompanyTemplate, "Công ty");

        Assert.Empty(store.Units);
        Assert.Equal(4, preview.Nodes.Count);
        Assert.Contains(preview.Nodes, node => node.Path == "/cong-ty/ke-toan");

        var written = await manager.ApplyTemplateAsync(new ApplyOrgStructureTemplateInput(
            OrgId: OrgA,
            TenantId: TenantA,
            TemplateCode: preview.TemplateCode,
            RootName: preview.RootName,
            Confirmed: true,
            Nodes: preview.Nodes,
            UnitTypeCodeToIdMap: TestUnitTypeCodeToIdMap));

        Assert.Equal(4, written.Count);
        Assert.All(written, unit => Assert.Equal(OrgA, unit.OrgId));
        Assert.Equal(4, store.Units.Count);
    }

    [Fact]
    public async Task Apply_RejectsUnconfirmedMismatchAndSecondApply()
    {
        var manager = CreateManager(new MemoryStore());
        var preview = manager.PreviewTemplate(OrgStructureLimits.SimpleCompanyTemplate, "Công ty");

        var missingConfirm = await Assert.ThrowsAsync<BadRequestException>(() => manager.ApplyTemplateAsync(
            new ApplyOrgStructureTemplateInput(OrgA, TenantA, preview.TemplateCode, preview.RootName, false, preview.Nodes, TestUnitTypeCodeToIdMap)));
        Assert.Equal(OrgStructureErrorCode.InvalidInput, missingConfirm.Code);

        var tampered = preview.Nodes.Select(node => node with { Name = node.Name + " x" }).ToArray();
        var mismatch = await Assert.ThrowsAsync<BadRequestException>(() => manager.ApplyTemplateAsync(
            new ApplyOrgStructureTemplateInput(OrgA, TenantA, preview.TemplateCode, preview.RootName, true, tampered, TestUnitTypeCodeToIdMap)));
        Assert.Equal(OrgStructureErrorCode.InvalidInput, mismatch.Code);

        await manager.ApplyTemplateAsync(new ApplyOrgStructureTemplateInput(
            OrgA, TenantA, preview.TemplateCode, preview.RootName, true, preview.Nodes, TestUnitTypeCodeToIdMap));
        var second = await Assert.ThrowsAsync<ConflictException>(() => manager.ApplyTemplateAsync(
            new ApplyOrgStructureTemplateInput(OrgA, TenantA, preview.TemplateCode, preview.RootName, true, preview.Nodes, TestUnitTypeCodeToIdMap)));
        Assert.Equal(OrgStructureErrorCode.TemplateNotEmpty, second.Code);
    }

    [Fact]
    public async Task Move_RewritesDescendantPaths_AndRejectsOtherOrgOrCycle()
    {
        var manager = CreateManager(new MemoryStore());
        var root = await manager.CreateUnitAsync(Unit(OrgA, "ha-noi", "Hà Nội", SuggestedUnitTypes.Branch, null));
        var child = await manager.CreateUnitAsync(Unit(OrgA, "phong-ve", "Phòng vé", SuggestedUnitTypes.Department, root.Id));
        var grandchild = await manager.CreateUnitAsync(Unit(OrgA, "quay-01", "Quầy 01", SuggestedUnitTypes.Section, child.Id));
        var sibling = await manager.CreateUnitAsync(Unit(OrgA, "da-nang", "Đà Nẵng", SuggestedUnitTypes.Branch, null));
        var other = await manager.CreateUnitAsync(Unit(OrgB, "sai-gon", "Sài Gòn", SuggestedUnitTypes.Branch, null));

        var moved = await manager.MoveUnitAsync(child.Id, sibling.Id);
        var descendants = await manager.GetDescendantsAsync(sibling.Id);

        Assert.Equal("/da-nang/phong-ve", moved.Path);
        Assert.Contains(descendants, unit => unit.Id == grandchild.Id && unit.Path == "/da-nang/phong-ve/quay-01");

        var crossOrg = await Assert.ThrowsAsync<BadRequestException>(() => manager.MoveUnitAsync(moved.Id, other.Id));
        Assert.Equal(OrgStructureErrorCode.InvalidParent, crossOrg.Code);

        var cycle = await Assert.ThrowsAsync<BadRequestException>(() => manager.MoveUnitAsync(sibling.Id, grandchild.Id));
        Assert.Equal(OrgStructureErrorCode.InvalidParent, cycle.Code);
    }

    [Fact]
    public async Task SetInactive_Succeeds()
    {
        var manager = CreateManager(new MemoryStore());
        var branch = await manager.CreateUnitAsync(Unit(OrgA, "ha-noi", "Hà Nội", SuggestedUnitTypes.Branch, null));

        var inactive = await manager.SetUnitActiveAsync(branch.Id, false);
        Assert.False(inactive.IsActive);
    }

    [Fact]
    public async Task GetDescendants_ReturnsEveryLowerLevel()
    {
        var manager = CreateManager(new MemoryStore());
        Guid? parentId = null;
        Guid rootId = Guid.Empty;
        foreach (var code in new[] { "n1", "n2", "n3", "n4", "n5" })
        {
            var created = await manager.CreateUnitAsync(Unit(OrgA, code, code, SuggestedUnitTypes.Department, parentId));
            if (parentId is null)
                rootId = created.Id;
            parentId = created.Id;
        }

        var descendants = await manager.GetDescendantsAsync(rootId);
        Assert.Equal(4, descendants.Count);
        Assert.Equal("/n1/n2/n3/n4/n5", descendants[^1].Path);
    }

    // -- FR-001: Tạo đơn vị -----------------------------------------------

    [Fact]
    public async Task CreateUnit_DuplicateCode_RejectsConflict()
    {
        var manager = CreateManager(new MemoryStore());
        await manager.CreateUnitAsync(Unit(OrgA, "pkt", "Phòng Kế toán", SuggestedUnitTypes.Department, null));

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.CreateUnitAsync(Unit(OrgA, "pkt", "Phòng Kế toán 2", SuggestedUnitTypes.Department, null)));
        Assert.Equal(OrgStructureErrorCode.CodeAlreadyExists, error.Code);
    }

    [Fact]
    public async Task CreateUnit_BusinessProfileId_IsStored()
    {
        var store = new MemoryStore();
        var manager = CreateManager(store);
        var bpId = Guid.NewGuid();

        var unit = await manager.CreateUnitAsync(new CreateOrganizationalUnitInput(
            OrgA, TenantA, "pkt", "Phòng Kế toán", TestUnitTypeId, null, 0, bpId));

        Assert.Equal(bpId, unit.BusinessProfileId);
    }

    [Fact]
    public async Task CreateUnit_NullBusinessProfileId_Succeeds()
    {
        var store = new MemoryStore();
        var manager = CreateManager(store);

        var unit = await manager.CreateUnitAsync(new CreateOrganizationalUnitInput(
            OrgA, TenantA, "pkt", "Phòng Kế toán", TestUnitTypeId, null, 0, null));

        Assert.Null(unit.BusinessProfileId);
    }

    [Fact]
    public async Task CreateUnit_InactiveParent_Rejects()
    {
        var store = new MemoryStore();
        var manager = CreateManager(store);
        var parent = await manager.CreateUnitAsync(Unit(OrgA, "bgd", "Ban GĐ", SuggestedUnitTypes.Division, null));
        await manager.SetUnitActiveAsync(parent.Id, false);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.CreateUnitAsync(Unit(OrgA, "pkt", "Phòng KT", SuggestedUnitTypes.Department, parent.Id)));
        Assert.Equal(OrgStructureErrorCode.ParentInactive, error.Code);
    }

    // -- FR-002: Sửa đơn vị ------------------------------------------------

    [Fact]
    public async Task UpdateUnit_RenameCode_RewritesPath()
    {
        var manager = CreateManager(new MemoryStore());
        var root = await manager.CreateUnitAsync(Unit(OrgA, "ha-noi", "Hà Nội", SuggestedUnitTypes.Branch, null));
        var child = await manager.CreateUnitAsync(Unit(OrgA, "phong-ve", "Phòng vé", SuggestedUnitTypes.Department, root.Id));

        var updated = await manager.UpdateUnitAsync(child.Id,
            new UpdateOrganizationalUnitInput("quay-ve", "Quầy vé", TestUnitTypeId, 0, null));

        Assert.Equal("/ha-noi/quay-ve", updated.Path);
    }

    [Fact]
    public async Task UpdateUnit_DuplicateCode_Rejects()
    {
        var manager = CreateManager(new MemoryStore());
        await manager.CreateUnitAsync(Unit(OrgA, "pkt", "Phòng KT", SuggestedUnitTypes.Department, null));
        var other = await manager.CreateUnitAsync(Unit(OrgA, "pns", "Phòng NS", SuggestedUnitTypes.Department, null));

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.UpdateUnitAsync(other.Id,
                new UpdateOrganizationalUnitInput("pkt", "Phòng NS", TestUnitTypeId, 0, null)));
        Assert.Equal(OrgStructureErrorCode.CodeAlreadyExists, error.Code);
    }

    // -- FR-004: Kích hoạt khi cha vô hiệu --------------------------------

    [Fact]
    public async Task ActivateUnit_InactiveParent_Rejects()
    {
        var manager = CreateManager(new MemoryStore());
        var parent = await manager.CreateUnitAsync(Unit(OrgA, "bgd", "Ban GĐ", SuggestedUnitTypes.Division, null));
        var child = await manager.CreateUnitAsync(Unit(OrgA, "pkt", "Phòng KT", SuggestedUnitTypes.Department, parent.Id));
        await manager.SetUnitActiveAsync(child.Id, false);
        await manager.SetUnitActiveAsync(parent.Id, false);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.SetUnitActiveAsync(child.Id, true));
        Assert.Equal(OrgStructureErrorCode.ParentInactive, error.Code);
    }

    [Fact]
    public async Task ActivateRootUnit_Succeeds()
    {
        var manager = CreateManager(new MemoryStore());
        var root = await manager.CreateUnitAsync(Unit(OrgA, "bgd", "Ban GĐ", SuggestedUnitTypes.Division, null));
        await manager.SetUnitActiveAsync(root.Id, false);

        var activated = await manager.SetUnitActiveAsync(root.Id, true);
        Assert.True(activated.IsActive);
    }

    // -- LegalEntity: Create, Update, SetActive ----------------------------

    [Fact]
    public async Task CreateLegalEntity_DuplicateCode_Rejects()
    {
        var manager = CreateManager(new MemoryStore());
        await manager.CreateLegalEntityAsync(new CreateLegalEntityInput(OrgA, "pl1", "PL Alpha", null));

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.CreateLegalEntityAsync(new CreateLegalEntityInput(OrgA, "pl1", "PL Beta", null)));
        Assert.Equal(OrgStructureErrorCode.CodeAlreadyExists, error.Code);
    }

    [Fact]
    public async Task UpdateLegalEntity_Succeeds()
    {
        var manager = CreateManager(new MemoryStore());
        var created = await manager.CreateLegalEntityAsync(new CreateLegalEntityInput(OrgA, "pl1", "PL Alpha", "0100100100"));

        var updated = await manager.UpdateLegalEntityAsync(created.Id,
            new UpdateLegalEntityInput("pl1-new", "PL Alpha mới", "0100100101"));

        Assert.Equal("pl1-new", updated.Code);
        Assert.Equal("PL Alpha mới", updated.Name);
    }

    [Fact]
    public async Task DeactivateLegalEntity_InUseByActiveUnit_Rejects()
    {
        var store = new MemoryStore();
        var manager = CreateManager(store);
        var legal = await manager.CreateLegalEntityAsync(new CreateLegalEntityInput(OrgA, "pl1", "PL Alpha", null));
        await manager.CreateUnitAsync(new CreateOrganizationalUnitInput(
            OrgA, TenantA, "cn-hn", "Chi nhánh HN", TestUnitTypeId, null, 0, legal.Id));

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => manager.SetLegalEntityActiveAsync(legal.Id, false));
        Assert.Equal(OrgStructureErrorCode.InvalidLegalEntity, error.Code);
    }

    [Fact]
    public async Task DeactivateLegalEntity_NoActiveUnit_Succeeds()
    {
        var manager = CreateManager(new MemoryStore());
        var legal = await manager.CreateLegalEntityAsync(new CreateLegalEntityInput(OrgA, "pl1", "PL Alpha", null));

        var inactive = await manager.SetLegalEntityActiveAsync(legal.Id, false);
        Assert.False(inactive.IsActive);
    }

    // -- Helpers -----------------------------------------------------------

    private static readonly Guid OrgA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OrgB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid TenantA = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid TestUnitTypeId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly IReadOnlyDictionary<string, Guid> TestUnitTypeCodeToIdMap = new Dictionary<string, Guid>
    {
        [SuggestedUnitTypes.Group] = TestUnitTypeId,
        [SuggestedUnitTypes.Company] = TestUnitTypeId,
        [SuggestedUnitTypes.LegalEntityNode] = TestUnitTypeId,
        [SuggestedUnitTypes.Region] = TestUnitTypeId,
        [SuggestedUnitTypes.Branch] = TestUnitTypeId,
        [SuggestedUnitTypes.Division] = TestUnitTypeId,
        [SuggestedUnitTypes.Department] = TestUnitTypeId,
        [SuggestedUnitTypes.Section] = TestUnitTypeId,
        [SuggestedUnitTypes.TeamNode] = TestUnitTypeId,
    };

    private static CreateOrganizationalUnitInput Unit(Guid orgId, string code, string name, string _unitType, Guid? parentId) =>
        new(orgId, TenantA, code, name, TestUnitTypeId, parentId, 0, null);

    private static OrgStructureManager<TestUnit, TestLegal> CreateManager(MemoryStore store) =>
        new(store, new AllowOrgCatalog());

    private sealed class AllowOrgCatalog : IOrgCatalog
    {
        public Task<OrgDescriptor?> GetAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OrgDescriptor?>(null);

        public Task<OrgDescriptor?> GetByCodeAsync(string code, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult<OrgDescriptor?>(null);

        public Task<IReadOnlyList<OrgDescriptor>> ListAsync(
            Guid tenantId,
            Platform.DDD.Domain.Shared.Enums.CatalogLockLevel? lockLevel = null,
            string? search = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OrgDescriptor>>([]);

        public Task ValidateForAssignmentAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class TestUnit : IOrganizationalUnitEntity
    {
        public Guid Id { get; set; }
        public Guid OrgId { get; set; }
        public Guid TenantId { get; set; }
        public Guid? ParentId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public Guid UnitTypeCatalogItemId { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public Guid? BusinessProfileId { get; set; }
        public string Path { get; set; } = string.Empty;
    }

    private sealed class TestLegal : ILegalEntityEntity
    {
        public Guid Id { get; set; }
        public Guid OrgId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? TaxId { get; set; }
        public bool IsActive { get; set; }
    }

    private sealed class MemoryStore : IOrgStructureStore<TestUnit, TestLegal>
    {
        public List<TestUnit> Units { get; } = [];
        public List<TestLegal> Legals { get; } = [];

        public Task<TestUnit?> FindUnitAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Units.FirstOrDefault(unit => unit.Id == id));

        public Task<IReadOnlyList<TestUnit>> ListUnitsAsync(Guid orgId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TestUnit>>(Units.Where(unit => unit.OrgId == orgId).ToArray());

        public Task AddUnitAsync(TestUnit entity, CancellationToken cancellationToken)
        {
            Units.Add(entity);
            return Task.CompletedTask;
        }

        public Task<TestLegal?> FindLegalEntityAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Legals.FirstOrDefault(entity => entity.Id == id));

        public Task<IReadOnlyList<TestLegal>> ListLegalEntitiesAsync(Guid orgId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TestLegal>>(Legals.Where(entity => entity.OrgId == orgId).ToArray());

        public Task AddLegalEntityAsync(TestLegal entity, CancellationToken cancellationToken)
        {
            Legals.Add(entity);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
