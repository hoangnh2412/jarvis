using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Moq;
using Platform.Authentication;
using Platform.Caching;
using Platform.Common.Encryption;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Setting.API.Services;
using Platform.Modules.Setting.Definitions;
using Platform.Modules.Setting.Services;
using UnitTest.ImportExport.Helpers;
using SettingEntity = Platform.Modules.Setting.EntityFramework.Entities.Setting;

namespace UnitTest.Setting;

/// <summary>ADR 2026-11-19 realm-scope-lock D6 + SET-BR-001 (3 phạm vi).</summary>
public sealed class SettingScopeTests
{
    [Fact(DisplayName = "Phạm vi Platform: chuyển UoW sang mã tenant dành riêng, không đòi tenant đang làm việc")]
    public async Task Platform_scope_uses_reserved_tenant()
    {
        var unitOfWork = new RecordingUnitOfWork();
        var manager = CreateManager(unitOfWork, new FixedScope(SettingScopeLevel.Platform), currentTenant: null);

        await Assert.ThrowsAsync<RepositoryReachedException>(() => manager.GetAsync("any.key"));

        Assert.Equal(PlatformSettingScope.TenantId, unitOfWork.SwitchedTenant);
    }

    [Fact(DisplayName = "Phạm vi tenant: dùng tenant đang làm việc, không chuyển UoW")]
    public async Task Tenant_scope_uses_current_tenant()
    {
        var unitOfWork = new RecordingUnitOfWork();
        var manager = CreateManager(unitOfWork, new FixedScope(SettingScopeLevel.Tenant), currentTenant: Guid.NewGuid());

        await Assert.ThrowsAsync<RepositoryReachedException>(() => manager.GetAsync("any.key"));

        Assert.Null(unitOfWork.SwitchedTenant);
    }

    [Fact(DisplayName = "Phạm vi tenant thiếu tenant → TenantRequired, giữ hành vi cũ")]
    public async Task Tenant_scope_without_tenant_is_rejected()
    {
        var manager = CreateManager(new RecordingUnitOfWork(), new FixedScope(SettingScopeLevel.Tenant), currentTenant: null);

        await Assert.ThrowsAsync<BadRequestException>(() => manager.GetAsync("any.key"));
    }

    [Fact(DisplayName = "Phạm vi Org: dùng tenant + orgId, không chuyển UoW")]
    public async Task Org_scope_uses_current_org()
    {
        var unitOfWork = new RecordingUnitOfWork();
        var orgId = Guid.NewGuid();
        var manager = CreateManager(unitOfWork, new FixedScope(SettingScopeLevel.Org, orgId: orgId), currentTenant: Guid.NewGuid());

        await Assert.ThrowsAsync<RepositoryReachedException>(() => manager.GetAsync("any.key"));

        Assert.Null(unitOfWork.SwitchedTenant); // Org scope does NOT switch UoW
    }

    [Fact(DisplayName = "Phạm vi Org thiếu OrgId → OrgRequired")]
    public async Task Org_scope_without_org_is_rejected()
    {
        var manager = CreateManager(new RecordingUnitOfWork(), new FixedScope(SettingScopeLevel.Org, orgId: null), currentTenant: Guid.NewGuid());

        await Assert.ThrowsAsync<BadRequestException>(() => manager.GetAsync("any.key"));
    }

    [Theory(DisplayName = "RealmSettingScope theo claim realm + org")]
    [InlineData(AccessTokenRealm.Platform, null, SettingScopeLevel.Platform)]
    [InlineData(AccessTokenRealm.App, null, SettingScopeLevel.Tenant)]
    [InlineData(AccessTokenRealm.App, "11111111-1111-1111-1111-111111111111", SettingScopeLevel.Org)]
    [InlineData(null, null, SettingScopeLevel.Tenant)]
    public void Realm_setting_scope_follows_realm_and_org_claim(string? realm, string? orgId, SettingScopeLevel expected)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) };
        if (realm is not null)
            claims.Add(new Claim(AccessTokenRealm.ClaimType, realm));
        if (orgId is not null)
            claims.Add(new Claim(AccessTokenClaims.OrgId, orgId));
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };

        var scope = new RealmSettingScope(new HttpContextAccessor { HttpContext = context });

        Assert.Equal(expected, scope.Level);
    }

    [Theory(DisplayName = "RealmSettingScope.IsAdmin theo role claim")]
    [InlineData("Admin", true)]
    [InlineData("TenantAdmin", true)]
    [InlineData("OrgAdmin", true)]
    [InlineData("User", false)]
    [InlineData(null, false)]
    public void Realm_setting_scope_detects_admin_role(string? role, bool expectedIsAdmin)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) };
        claims.Add(new Claim(AccessTokenRealm.ClaimType, AccessTokenRealm.App));
        if (role is not null)
            claims.Add(new Claim(ClaimTypes.Role, role));
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };

        var scope = new RealmSettingScope(new HttpContextAccessor { HttpContext = context });

        Assert.Equal(expectedIsAdmin, scope.IsAdmin);
    }

    private static SettingManager<SettingEntity, RecordingUnitOfWork, TestTenantIdentity> CreateManager(
        RecordingUnitOfWork unitOfWork,
        ISettingScope scope,
        Guid? currentTenant)
    {
        var tenant = new StubCurrentTenant();
        tenant.SetTenantId(currentTenant);
        return new SettingManager<SettingEntity, RecordingUnitOfWork, TestTenantIdentity>(
            unitOfWork,
            tenant,
            new SettingDefinitionRegistry([]),
            new Mock<ICacheService>().Object,
            Options.Create(new EncryptionOptions()),
            scope);
    }

    private sealed class FixedScope(SettingScopeLevel level, Guid? orgId = null, bool isAdmin = false) : ISettingScope
    {
        public SettingScopeLevel Level { get; } = level;
        public Guid? OrgId { get; } = orgId;
        public bool IsAdmin { get; } = isAdmin;
    }

    private sealed class RepositoryReachedException : Exception;

    /// <summary>Ghi lại tenant được chuyển; dừng ở bước lấy repository.</summary>
    private sealed class RecordingUnitOfWork : IUnitOfWork
    {
        public Guid? SwitchedTenant { get; private set; }

        public Task SwitchDbContextAsync(Guid tenantId, CancellationToken cancellationToken = default)
        {
            SwitchedTenant = tenantId;
            return Task.CompletedTask;
        }

        public Task<TRepository> GetRepositoryAsync<TRepository>(CancellationToken cancellationToken = default)
            where TRepository : IRepository =>
            throw new RepositoryReachedException();

        public Task<IStorageContext> GetDbContextAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);

        public Task<TTransaction> BeginTransactionAsync<TTransaction>(
            IsolationLevel isolation = IsolationLevel.ReadCommitted,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<TTransaction> UseTransactionAsync<TTransaction>(
            IDbTransaction transaction,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
