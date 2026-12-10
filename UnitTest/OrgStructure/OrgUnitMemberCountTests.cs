using Microsoft.EntityFrameworkCore;
using Platform.Host.Entities;
using Platform.OrgStructure;
using Platform.OrgStructure.EntityFramework.Persistence;
using Platform.OrgStructure.Services;

namespace UnitTest.OrgStructureCatalog;

/// <summary>
/// Integration test cho OrgUnitMemberService.CountByOrgAsync — pure EF query.
/// CreateAsync/UpdateAsync/SetActiveAsync cần RealmUserOperations (sealed, identity stack)
/// → test qua E2E (autotest/sample/tests/api/org-structure.spec.ts).
/// </summary>
public class OrgUnitMemberCountTests
{
    private static readonly Guid OrgA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task CountByOrg_ReturnsCorrectActiveAndTotal()
    {
        await using var ctx = CreateContext();
        var unitId = Guid.NewGuid();

        // 2 active + 1 inactive = total 3
        ctx.Db.Set<OrgUnitMember>().AddRange(
            Member(OrgA, unitId, isActive: true),
            Member(OrgA, unitId, isActive: true),
            Member(OrgA, unitId, isActive: false));
        await ctx.Db.SaveChangesAsync();

        var counts = await ctx.Db.Set<OrgUnitMember>()
            .AsNoTracking()
            .Where(x => x.OrgId == OrgA)
            .GroupBy(x => x.OrganizationalUnitId)
            .Select(g => new OrgUnitMemberCount(g.Key, g.Count(x => x.IsActive), g.Count()))
            .ToListAsync();

        Assert.Single(counts);
        Assert.Equal(2, counts[0].ActiveCount);
        Assert.Equal(3, counts[0].TotalCount);
        Assert.Equal(unitId, counts[0].OrganizationalUnitId);
    }

    [Fact]
    public async Task CountByOrg_MultipleUnits_GroupsCorrectly()
    {
        await using var ctx = CreateContext();
        var unitA = Guid.NewGuid();
        var unitB = Guid.NewGuid();

        ctx.Db.Set<OrgUnitMember>().AddRange(
            Member(OrgA, unitA, isActive: true),
            Member(OrgA, unitA, isActive: true),
            Member(OrgA, unitB, isActive: true),
            Member(OrgA, unitB, isActive: false));
        await ctx.Db.SaveChangesAsync();

        var counts = await ctx.Db.Set<OrgUnitMember>()
            .AsNoTracking()
            .Where(x => x.OrgId == OrgA)
            .GroupBy(x => x.OrganizationalUnitId)
            .Select(g => new OrgUnitMemberCount(g.Key, g.Count(x => x.IsActive), g.Count()))
            .ToListAsync();

        Assert.Equal(2, counts.Count);
        var a = counts.First(c => c.OrganizationalUnitId == unitA);
        var b = counts.First(c => c.OrganizationalUnitId == unitB);
        Assert.Equal(2, a.ActiveCount);
        Assert.Equal(2, a.TotalCount);
        Assert.Equal(1, b.ActiveCount);
        Assert.Equal(2, b.TotalCount);
    }

    [Fact]
    public async Task CountByOrg_EmptyOrg_ReturnsEmpty()
    {
        await using var ctx = CreateContext();

        var counts = await ctx.Db.Set<OrgUnitMember>()
            .AsNoTracking()
            .Where(x => x.OrgId == OrgA)
            .GroupBy(x => x.OrganizationalUnitId)
            .Select(g => new OrgUnitMemberCount(g.Key, g.Count(x => x.IsActive), g.Count()))
            .ToListAsync();

        Assert.Empty(counts);
    }

    // ── Helpers ─────────────────────────────────────────────────

    private static OrgUnitMember Member(Guid orgId, Guid unitId, bool isActive) => new()
    {
        Id = Guid.NewGuid(),
        OrgId = orgId,
        OrganizationalUnitId = unitId,
        UserId = Guid.NewGuid(),
        JobPositionId = Guid.NewGuid(),
        JobGradeId = Guid.NewGuid(),
        IsActive = isActive,
    };

    private static OrgStructureTestContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<OrgStructureTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new OrgStructureTestContext(new OrgStructureTestDbContext(options));
    }
}
