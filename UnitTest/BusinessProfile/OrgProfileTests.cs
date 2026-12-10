using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Moq;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.BusinessProfile;
using Platform.Modules.BusinessProfile.Api.Controllers;
using Platform.Modules.BusinessProfile.Api.Models;
using Platform.Modules.BusinessProfile.EntityFramework;
using Platform.MultiOrg;
using Platform.Multitenancy;
using Platform.Orgs.Abstractions;

namespace UnitTest.BusinessProfile;

/// <summary>ADR 2026-11-19 realm-scope-lock D5 (T11): hồ sơ Org chỉ xem và sửa, chủ hồ sơ = org của phạm vi request.</summary>
public sealed class BusinessProfileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid OrgId = Guid.NewGuid();

    [Fact(DisplayName = "GET khi chưa có hồ sơ: 200, hồ sơ trống kèm mã + tên org từ catalog")]
    public async Task Get_without_row_returns_default_with_catalog_label()
    {
        await using var fixture = Fixture.Create();
        using var _ = fixture.EnterScope();

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.Get(CancellationToken.None));

        var body = Assert.IsType<BusinessProfileResponse>(result.Value);
        Assert.Equal(OrgId, body.Org.Id);
        Assert.Equal("ORG1", body.Org.Code);
        Assert.Equal("Org một", body.Org.Name);
        Assert.Null(body.Core.Address);
        Assert.Equal(0, await fixture.Db.Set<BusinessProfileEntity>().CountAsync());
    }

    [Fact(DisplayName = "PUT hai lần → đúng 1 bản ghi, chủ sở hữu loại Org")]
    public async Task Put_twice_upserts_single_row()
    {
        await using var fixture = Fixture.Create();
        using var _ = fixture.EnterScope();

        await fixture.Controller.Put(Body("Địa chỉ 1"), CancellationToken.None);
        var second = Assert.IsType<OkObjectResult>(await fixture.Controller.Put(Body("Địa chỉ 2"), CancellationToken.None));

        var rows = await fixture.Db.Set<BusinessProfileEntity>().ToListAsync();
        var row = Assert.Single(rows);
        Assert.Equal(BusinessProfileOwnerType.Org, row.OwnerType);
        Assert.Equal(OrgId, row.OwnerId);
        Assert.Equal("Địa chỉ 2", Assert.IsType<BusinessProfileResponse>(second.Value).Core.Address);
    }

    [Fact(DisplayName = "Không có org trong phạm vi → 98703")]
    public async Task Missing_working_org_is_forbidden()
    {
        await using var fixture = Fixture.Create();

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => fixture.Controller.Get(CancellationToken.None));

        Assert.Equal(BusinessProfileErrorCode.WorkingOrgMissing, error.Code);
    }

    [Fact(DisplayName = "Route /app/org-profile chỉ có GET + PUT; body không mang OrgId")]
    public void Contract_has_no_create_and_no_org_id_in_body()
    {
        var route = typeof(BusinessProfileController).GetCustomAttribute<RouteAttribute>()?.Template;
        Assert.Equal("api/v{version:apiVersion}/app/org-profile", route);

        var verbs = typeof(BusinessProfileController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(method => method.GetCustomAttributes<HttpMethodAttribute>())
            .SelectMany(attribute => attribute.HttpMethods)
            .OrderBy(verb => verb)
            .ToArray();
        Assert.Equal(["GET", "PUT"], verbs);

        Assert.DoesNotContain(
            typeof(BusinessProfileController.BusinessProfileSaveBody).GetProperties(),
            property => property.Name.Contains("Org", StringComparison.OrdinalIgnoreCase));
    }

    private static BusinessProfileController.BusinessProfileSaveBody Body(string address) =>
        new() { Core = new BusinessProfileContent { TaxCode = "0123456789", Address = address } };

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly CurrentOrgAccessor _orgs;
        private readonly CurrentTenantAccessor _tenants;

        private Fixture(ProfileDbContext db, CurrentOrgAccessor orgs, CurrentTenantAccessor tenants, BusinessProfileController controller)
        {
            Db = db;
            _orgs = orgs;
            _tenants = tenants;
            Controller = controller;
        }

        public ProfileDbContext Db { get; }

        public BusinessProfileController Controller { get; }

        public static Fixture Create()
        {
            var db = new ProfileDbContext(new DbContextOptionsBuilder<ProfileDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            var orgs = new CurrentOrgAccessor();
            var tenants = new CurrentTenantAccessor();
            var catalog = new Mock<IOrgCatalog>();
            catalog.Setup(item => item.GetAsync(OrgId, TenantId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OrgDescriptor { Id = OrgId, TenantId = TenantId, Code = "ORG1", Name = "Org một" });

            var service = new BusinessProfileService(new EfBusinessProfileStore(new Provider(db)), [], tenants, orgs, new StubCurrentUser());
            var controller = new BusinessProfileController(service, new BusinessProfileWorkingOwner(orgs), tenants, catalog.Object);
            return new Fixture(db, orgs, tenants, controller);
        }

        public IDisposable EnterScope() => new Scope(_orgs.BeginScope(OrgId), _tenants.BeginScope(TenantId));

        public ValueTask DisposeAsync() => Db.DisposeAsync();

        private sealed class Scope(IDisposable org, IDisposable tenant) : IDisposable
        {
            public void Dispose()
            {
                org.Dispose();
                tenant.Dispose();
            }
        }
    }

    private sealed class Provider(DbContext db) : IBusinessProfileDbContextProvider
    {
        public DbContext DbContext { get; } = db;
    }

    private sealed class ProfileDbContext(DbContextOptions<ProfileDbContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyBusinessProfileModel("public");
    }

    private sealed class StubCurrentUser : ICurrentUser<CurrentUserInfo>
    {
        private static readonly Guid TestUserId = Guid.NewGuid();

        public Task<CurrentUserInfo?> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<CurrentUserInfo?>(new CurrentUserInfo { UserId = TestUserId });
    }
}