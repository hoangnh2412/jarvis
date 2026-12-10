using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.IdentityAdmin;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.Multitenancy;
using Platform.Modules.IdentityAdmin.Services;
using Platform.Orgs.Services;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

namespace UnitTest.TenantCatalog;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D3 + DEC-ARC-009 (T15): tạo tenant → tài khoản <c>TENANT_ADMIN</c> gán tenant;
/// tạo org → tài khoản <c>ORG_ADMIN</c> gán tenant + org. Vai trò hệ thống nhân bản từ Master sang CSDL tenant.
/// Site App thấy org của tenant con qua <see cref="SubtreeOrgTenantVisibility"/>.
/// </summary>
public sealed class CatalogAdminProvisionerTests : IDisposable
{
    private static readonly Guid TenantId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private static readonly Guid OrgId = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private sealed class StoreContext(DbContextOptions options) : IdentityDbContextBase(options);

    /// <summary>Ghi lại ambient tenant tại lúc identity store được chạm — đây là lúc kết nối thật sẽ chọn CSDL.</summary>
    private sealed class Store(IdentityDbContextBase context, ICurrentTenantAccessor? accessor = null) : IPlatformIdentityStore, IAppIdentityStore
    {
        public List<Guid?> SeenTenantIds { get; } = [];

        public IdentityDbContextBase DbContext
        {
            get
            {
                if (accessor is not null)
                    SeenTenantIds.Add(accessor.TenantId);
                return context;
            }
        }
    }

    private readonly CurrentTenantAccessor _accessor = new();

    private readonly StoreContext _master = Create();

    private readonly StoreContext _tenant = Create();

    private readonly PasswordHasher<User> _hasher = new();

    public CatalogAdminProvisionerTests()
    {
        _master.Roles.Add(SystemRole(SystemAuthorizationAligner.TenantAdminRole, 10));
        _master.Roles.Add(SystemRole(SystemAuthorizationAligner.OrgAdminRole, 20));
        _master.SaveChanges();
    }

    [Fact(DisplayName = "Tạo tenant → user TENANT_ADMIN gán TenantId, không OrgId, vai trò nhân bản vào CSDL tenant")]
    public async Task Tenant_admin_is_created_in_tenant_scope()
    {
        var result = await CreateProvisioner().ProvisionTenantAdminAsync(
            TenantId,
            new CatalogAdminAccountInput { Username = "ta", Email = "", Password = "P@ss-123", DisplayName = "Tenant Admin" });

        var user = await _tenant.Users.SingleAsync(row => row.Id == result.UserId);
        Assert.Equal(TenantId, user.TenantId);
        Assert.Null(user.OrgId);
        Assert.Equal("ta@catalog.local", user.Email);
        Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(user, user.PasswordHash!, "P@ss-123"));
        Assert.Equal(SystemAuthorizationAligner.TenantAdminRole.ToUpperInvariant(), await RoleOfAsync(user.Id));
    }

    [Fact(DisplayName = "Tạo org → user ORG_ADMIN gán TenantId + OrgId")]
    public async Task Org_admin_is_created_in_org_scope()
    {
        var result = await CreateProvisioner().ProvisionOrgAdminAsync(
            TenantId,
            OrgId,
            new CatalogAdminAccountInput { Username = "oa", Email = "oa@example.test", Password = "P@ss-123" });

        var user = await _tenant.Users.SingleAsync(row => row.Id == result.UserId);
        Assert.Equal(TenantId, user.TenantId);
        Assert.Equal(OrgId, user.OrgId);
        Assert.Equal(SystemAuthorizationAligner.OrgAdminRole.ToUpperInvariant(), await RoleOfAsync(user.Id));
    }

    [Fact(DisplayName = "Tenant không có trong catalog → 404 98606, không tạo tài khoản")]
    public async Task Unknown_tenant_is_rejected()
    {
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantDescriptor?)null);

        var error = await Assert.ThrowsAsync<NotFoundException>(() => CreateProvisioner(tenants.Object).ProvisionTenantAdminAsync(
            TenantId,
            new CatalogAdminAccountInput { Username = "ta", Password = "P@ss-123" }));
        Assert.Equal(IdentityAdminErrorCode.CatalogTenantNotFound, error.Code);
        Assert.Empty(await _tenant.Users.ToListAsync());
    }

    [Fact(DisplayName = "Thiếu mật khẩu → 400 98607")]
    public async Task Invalid_admin_input_is_bad_request()
    {
        var error = await Assert.ThrowsAsync<BadRequestException>(() => CreateProvisioner().ProvisionTenantAdminAsync(
            TenantId,
            new CatalogAdminAccountInput { Username = "ta", Password = " " }));

        Assert.Equal(IdentityAdminErrorCode.CatalogAdminInvalid, error.Code);
    }

    [Fact(DisplayName = "Identity của tenant mới được ghim ambient = tenantId khi ghi (mỗi tenant một CSDL — D2.1)")]
    public async Task Identity_writes_are_pinned_to_target_tenant()
    {
        var tenantStore = new Store(_tenant, _accessor);
        var provisioner = CreateProvisioner(tenantStore: tenantStore);

        Assert.Null(_accessor.TenantId);
        await provisioner.ProvisionTenantAdminAsync(TenantId, new CatalogAdminAccountInput { Username = "ta", Password = "P@ss-123" });

        Assert.NotEmpty(tenantStore.SeenTenantIds);
        Assert.All(tenantStore.SeenTenantIds, seen => Assert.Equal(TenantId, seen));
        Assert.Null(_accessor.TenantId);
    }

    [Fact(DisplayName = "SubtreeOrgTenantVisibility: thấy tenant đang làm việc và mọi tenant con (D2.1)")]
    public async Task Subtree_visibility_lists_working_tenant_and_descendants()
    {
        var child = Guid.NewGuid();
        var grandChild = Guid.NewGuid();
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.ListSubtreeAsync(TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new TenantDescriptor { Id = TenantId, Code = "root", Name = "Root" },
                new TenantDescriptor { Id = child, Code = "c", Name = "C", ParentId = TenantId },
                new TenantDescriptor { Id = grandChild, Code = "gc", Name = "GC", ParentId = child },
            ]);

        var visible = await new SubtreeOrgTenantVisibility(tenants.Object).ListVisibleTenantIdsAsync(TenantId);

        Assert.Equal([TenantId, child, grandChild], visible);
    }

    public void Dispose()
    {
        _master.Dispose();
        _tenant.Dispose();
    }

    private PlatformCatalogAdminProvisioner CreateProvisioner(ITenantManager? tenants = null, Store? tenantStore = null)
    {
        if (tenants is null)
        {
            var mock = new Mock<ITenantManager>();
            mock.Setup(manager => manager.GetByIdAsync(TenantId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TenantDescriptor { Id = TenantId, Code = "t", Name = "T" });
            tenants = mock.Object;
        }

        tenantStore ??= new Store(_tenant);
        return new PlatformCatalogAdminProvisioner(
            tenants,
            tenantStore,
            _hasher,
            new TenantBusinessRoleCopy(new Store(_master), tenantStore),
            _accessor);
    }

    private async Task<string?> RoleOfAsync(Guid userId)
    {
        var roleId = await _tenant.UserRoles.Where(row => row.UserId == userId).Select(row => row.RoleId).SingleAsync();
        return await _tenant.Roles.Where(role => role.Id == roleId).Select(role => role.NormalizedName).SingleAsync();
    }

    private static Role SystemRole(string name, int level) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        RoleLevel = level,
        IsSystemRole = true,
        ConcurrencyStamp = Guid.NewGuid().ToString(),
    };

    private static StoreContext Create() =>
        new(new DbContextOptionsBuilder<StoreContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
