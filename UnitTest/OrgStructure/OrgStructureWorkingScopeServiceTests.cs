using Moq;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.OrgStructure;
using Platform.OrgStructure.Services;
using Platform.Orgs.Services;
using Platform.Tenants.Services;

namespace UnitTest.OrgStructureCatalog;

/// <summary>Phạm vi tenant + org của API cơ cấu tổ chức — thiếu phạm vi do service ném, không do controller tự trả 403.</summary>
public class OrgStructureWorkingScopeServiceTests
{
    private static readonly Guid TenantA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OrgA = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task RequireAsync_Returns_Scope_When_Tenant_And_Org_Present()
    {
        var scope = await CreateService(TenantA, OrgA).RequireAsync();

        Assert.Equal(new OrgStructureWorkingScope(TenantA, OrgA), scope);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task RequireAsync_Throws_Forbidden_With_Code_When_Scope_Missing(bool hasTenant, bool hasOrg)
    {
        var service = CreateService(hasTenant ? TenantA : Guid.Empty, hasOrg ? OrgA : null);

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => service.RequireAsync());

        Assert.Equal(OrgStructureErrorCode.WorkingScopeMissing, error.Code);
        Assert.Equal("Thiếu tenant hoặc tổ chức đang làm việc.", error.Message);
    }

    [Fact]
    public async Task FindAsync_Returns_Null_When_Scope_Missing()
    {
        Assert.Null(await CreateService(null, OrgA).FindAsync());
    }

    private static OrgStructureWorkingScopeService<TenantCatalogProfile, OrgCatalogOrgProfile> CreateService(Guid? tenantId, Guid? orgId)
    {
        var tenant = new Mock<ICurrentTenant<TenantCatalogProfile>>();
        tenant.Setup(x => x.GetIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tenantId);
        var org = new Mock<ICurrentOrg<OrgCatalogOrgProfile>>();
        org.Setup(x => x.GetIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(orgId);
        return new OrgStructureWorkingScopeService<TenantCatalogProfile, OrgCatalogOrgProfile>(tenant.Object, org.Object);
    }
}
