using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.BusinessProfile;
using Platform.Modules.BusinessProfile.Api.Controllers;
using Platform.Modules.BusinessProfile.Api.Models;
using Platform.Modules.BusinessProfile.EntityFramework;
using Platform.MultiOrg;
using Platform.Multitenancy;

namespace UnitTest.BusinessProfile;

/// <summary>Hồ sơ Tenant — chủ hồ sơ = tenant đang làm việc (OwnerType.Tenant).</summary>
public sealed class TenantProfileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    [Fact(DisplayName = "GET khi chưa có hồ sơ: 200, hồ sơ trống")]
    public async Task Get_without_row_returns_default()
    {
        await using var fixture = Fixture.Create();
        using var _ = fixture.EnterScope();

        var result = Assert.IsType<OkObjectResult>(await fixture.Controller.Get(CancellationToken.None));

        var body = Assert.IsType<TenantProfileResponse>(result.Value);
        Assert.Null(body.Core.Address);
        Assert.Equal(0, await fixture.Db.Set<BusinessProfileEntity>().CountAsync());
    }

    [Fact(DisplayName = "PUT hai lần → đúng 1 bản ghi, chủ sở hữu loại Tenant")]
    public async Task Put_twice_upserts_single_row()
    {
        await using var fixture = Fixture.Create();
        using var _ = fixture.EnterScope();

        await fixture.Controller.Put(Body("Địa chỉ 1"), CancellationToken.None);
        var second = Assert.IsType<OkObjectResult>(await fixture.Controller.Put(Body("Địa chỉ 2"), CancellationToken.None));

        var rows = await fixture.Db.Set<BusinessProfileEntity>().ToListAsync();
        var row = Assert.Single(rows);
        Assert.Equal(BusinessProfileOwnerType.Tenant, row.OwnerType);
        Assert.Equal(TenantId, row.OwnerId);
        Assert.Equal("Địa chỉ 2", Assert.IsType<TenantProfileResponse>(second.Value).Core.Address);
    }

    [Fact(DisplayName = "Không có tenant trong phạm vi → ForbiddenException")]
    public async Task Missing_working_tenant_is_forbidden()
    {
        await using var fixture = Fixture.Create();

        var error = await Assert.ThrowsAsync<ForbiddenException>(() => fixture.Controller.Get(CancellationToken.None));

        Assert.Equal(BusinessProfileErrorCode.WorkingTenantMissing, error.Code);
    }

    [Fact(DisplayName = "Route /app/tenant-profile chỉ có GET + PUT")]
    public void Contract_has_get_and_put_only()
    {
        var route = typeof(TenantProfileController).GetCustomAttribute<RouteAttribute>()?.Template;
        Assert.Equal("api/v{version:apiVersion}/app/tenant-profile", route);

        var verbs = typeof(TenantProfileController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .SelectMany(method => method.GetCustomAttributes<HttpMethodAttribute>())
            .SelectMany(attribute => attribute.HttpMethods)
            .OrderBy(verb => verb)
            .ToArray();
        Assert.Equal(["GET", "PUT"], verbs);
    }

    private static TenantProfileController.TenantProfileSaveBody Body(string address) =>
        new() { Core = new BusinessProfileContent { TaxCode = "0123456789", Address = address } };

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly CurrentTenantAccessor _tenants;

        private Fixture(ProfileDbContext db, CurrentTenantAccessor tenants, TenantProfileController controller)
        {
            Db = db;
            _tenants = tenants;
            Controller = controller;
        }

        public ProfileDbContext Db { get; }

        public TenantProfileController Controller { get; }

        public static Fixture Create()
        {
            var db = new ProfileDbContext(new DbContextOptionsBuilder<ProfileDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            var orgs = new CurrentOrgAccessor();
            var tenants = new CurrentTenantAccessor();

            var service = new BusinessProfileService(new EfBusinessProfileStore(new Provider(db)), [], tenants, orgs, new StubCurrentUser());
            var controller = new TenantProfileController(service, tenants);
            return new Fixture(db, tenants, controller);
        }

        public IDisposable EnterScope() => _tenants.BeginScope(TenantId);

        public ValueTask DisposeAsync() => Db.DisposeAsync();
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
