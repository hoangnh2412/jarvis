namespace UnitTest.Account;

using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Platform.Multitenancy;
using Platform.Authentication.Identity.Domain;
using Platform.Authentication;
using Platform.Authentication.Jwt;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account;
using Platform.Modules.Account.Commands;
using Platform.Modules.Account.Services;
using Platform.Orgs.Abstractions;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

public sealed class AppLoginCommandHandlerTests
{
    private const string SigningKey = "Sample-Test-DevSigningKey-32bit!";

    [Fact]
    public async Task HandleAsync_throws_when_tenant_is_unknown()
    {
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantDescriptor?)null);

        var handler = new AppLoginCommandHandler(
            tenants.Object,
            new Mock<IOrgCatalog>().Object,
            new Mock<IAppIdentityStore>().Object,
            new PasswordHasher<User>(),
            CreateIssuer(),
            new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.None),
            new CurrentTenantAccessor(), Options.Create(new IdentityOptions()),
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());

        var ex = await Assert.ThrowsAsync<BusinessException>(() => handler.HandleAsync(
            new AppLoginCommand
            {
                TenantId = Guid.NewGuid(),
                OrgId = Guid.NewGuid(),
                UserName = "sampleuser",
                Password = "samplepass",
            },
            CancellationToken.None));
        Assert.Equal(AccountErrorCode.TenantUnavailable, ex.Code);
    }

    [Theory(DisplayName = "Thiếu tenant / org → mã riêng (ADR 2026-11-19 D2)")]
    [InlineData(false, true, AccountErrorCode.LoginTenantRequired)]
    [InlineData(true, false, AccountErrorCode.LoginOrgRequired)]
    public async Task HandleAsync_requires_tenant_and_org(bool hasTenant, bool hasOrg, string expectedCode)
    {
        var handler = new AppLoginCommandHandler(
            new Mock<ITenantManager>().Object,
            new Mock<IOrgCatalog>().Object,
            new Mock<IAppIdentityStore>().Object,
            new PasswordHasher<User>(),
            CreateIssuer(),
            new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.None),
            new CurrentTenantAccessor(), Options.Create(new IdentityOptions()),
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());

        var ex = await Assert.ThrowsAnyAsync<BusinessException>(() => handler.HandleAsync(
            new AppLoginCommand
            {
                TenantId = hasTenant ? Guid.NewGuid() : null,
                OrgId = hasOrg ? Guid.NewGuid() : null,
                UserName = "sampleuser",
                Password = "samplepass",
            },
            CancellationToken.None));
        Assert.Equal(expectedCode, ex.Code);
    }

    [Fact(DisplayName = "Token App mang org_id của hồ sơ tài khoản")]
    public async Task HandleAsync_emits_org_claim()
    {
        var orgId = Guid.NewGuid();
        var identity = await LoginAsync(Guid.NewGuid(), orgId, CreateConfiguration());

        Assert.Equal(orgId.ToString(), identity.FindFirst(AccessTokenClaims.OrgId)?.Value);
        Assert.Null(identity.FindFirst(AccessTokenClaims.AccessMode));
    }

    [Fact(DisplayName = "TenantId column is emitted and read back as ClaimTypes.GroupSid (default TenantClaimName)")]
    public async Task HandleAsync_emits_app_realm_and_tenant_claim()
    {
        var tenantId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var identity = await LoginAsync(tenantId, orgId, CreateConfiguration());

        Assert.Equal("app", identity.FindFirst("realm")?.Value);
        Assert.Equal(tenantId.ToString(), identity.FindFirst(ClaimTypes.GroupSid)?.Value);
    }

    [Fact(DisplayName = "Custom TenantClaimName is honoured")]
    public async Task HandleAsync_uses_configured_tenant_claim_name()
    {
        var tenantId = Guid.NewGuid();
        var identity = await LoginAsync(tenantId, Guid.NewGuid(), CreateConfiguration("tenant_id"));

        Assert.Equal(tenantId.ToString(), identity.FindFirst("tenant_id")?.Value);
        Assert.Null(identity.FindFirst(ClaimTypes.GroupSid));
    }

    [Theory(DisplayName = "Khoá đọc-ghi tenant → 403 98014; org → 403 98015 (sau mật khẩu — D4)")]
    [InlineData(CatalogLockLevel.ReadWrite, CatalogLockLevel.None, AccountErrorCode.TenantLocked)]
    [InlineData(CatalogLockLevel.ReadWrite, CatalogLockLevel.ReadWrite, AccountErrorCode.TenantLocked)]
    [InlineData(CatalogLockLevel.Write, CatalogLockLevel.ReadWrite, AccountErrorCode.OrgLocked)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.ReadWrite, AccountErrorCode.OrgLocked)]
    public async Task HandleAsync_rejects_read_write_lock(
        CatalogLockLevel tenantLock,
        CatalogLockLevel orgLock,
        string expectedCode)
    {
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            LoginAsync(Guid.NewGuid(), Guid.NewGuid(), CreateConfiguration(), new FixedLockReader(tenantLock, orgLock)));

        Assert.Equal(expectedCode, ex.Code);
    }

    [Fact(DisplayName = "Khoá đọc-ghi không lộ trước mật khẩu: sai mật khẩu vẫn là InvalidCredentials")]
    public async Task HandleAsync_checks_lock_after_password()
    {
        var ex = await Assert.ThrowsAsync<BusinessException>(() => LoginAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            CreateConfiguration(),
            new FixedLockReader(CatalogLockLevel.ReadWrite, CatalogLockLevel.ReadWrite),
            password: "wrong-password"));

        Assert.Equal(AccountErrorCode.InvalidCredentials, ex.Code);
    }

    [Theory(DisplayName = "Mức thật khoá ghi → token access_mode=readonly (D4)")]
    [InlineData(CatalogLockLevel.Write, CatalogLockLevel.None)]
    [InlineData(CatalogLockLevel.None, CatalogLockLevel.Write)]
    public async Task HandleAsync_write_lock_issues_read_only_token(CatalogLockLevel tenantLock, CatalogLockLevel orgLock)
    {
        var identity = await LoginAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            CreateConfiguration(),
            new FixedLockReader(tenantLock, orgLock));

        Assert.Equal(AccessTokenClaims.ReadOnlyMode, identity.FindFirst(AccessTokenClaims.AccessMode)?.Value);
    }

    [Fact(DisplayName = "Làm mới phiên khi tenant khoá đọc-ghi → 403 98014, refresh token không bị thu hồi")]
    public async Task Refresh_rejects_read_write_locked_tenant()
    {
        await using var db = CreateDb();
        var user = await SeedUserAsync(db, Guid.NewGuid(), Guid.NewGuid());
        var refreshToken = await IssueRefreshTokenAsync(db, user.Id);
        var handler = CreateRefreshHandler(db, new FixedLockReader(CatalogLockLevel.ReadWrite, CatalogLockLevel.None));

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => handler.HandleAsync(
            new AppRefreshTokenCommand { RefreshToken = refreshToken },
            CancellationToken.None));

        Assert.Equal(AccountErrorCode.TenantLocked, ex.Code);
        Assert.All(db.Set<UserRefreshToken>(), row => Assert.Null(row.RevokedAtUtc));
    }

    [Fact(DisplayName = "Làm mới phiên khi org khoá đọc-ghi → 403 98015; khoá ghi → token chỉ đọc")]
    public async Task Refresh_applies_org_lock()
    {
        await using var db = CreateDb();
        var user = await SeedUserAsync(db, Guid.NewGuid(), Guid.NewGuid());
        var blocked = CreateRefreshHandler(db, new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.ReadWrite));
        var readOnly = CreateRefreshHandler(db, new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.Write));

        var ex = await Assert.ThrowsAsync<ForbiddenException>(async () => await blocked.HandleAsync(
            new AppRefreshTokenCommand { RefreshToken = await IssueRefreshTokenAsync(db, user.Id) },
            CancellationToken.None));
        var result = await readOnly.HandleAsync(
            new AppRefreshTokenCommand { RefreshToken = await IssueRefreshTokenAsync(db, user.Id) },
            CancellationToken.None);
        var identity = await ValidateAsync(result.AccessToken);

        Assert.Equal(AccountErrorCode.OrgLocked, ex.Code);
        Assert.Equal(AccessTokenClaims.ReadOnlyMode, identity.FindFirst(AccessTokenClaims.AccessMode)?.Value);
    }

    [Fact(DisplayName = "Tài khoản tenant A đăng nhập vào tenant B → InvalidCredentials (T8)")]
    public async Task HandleAsync_rejects_account_of_other_tenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        await using var db = CreateDb();
        await SeedUserAsync(db, tenantA, Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            CreateLoginHandler(db, tenantB, orgB).HandleAsync(Command(tenantB, orgB), CancellationToken.None));

        Assert.Equal(AccountErrorCode.InvalidCredentials, ex.Code);
    }

    [Fact(DisplayName = "Org gửi lên khác org của tài khoản → InvalidCredentials, không đổi org trong phiên (T8)")]
    public async Task HandleAsync_rejects_org_other_than_account_org()
    {
        var tenant = Guid.NewGuid();
        var accountOrg = Guid.NewGuid();
        var otherOrg = Guid.NewGuid();
        await using var db = CreateDb();
        await SeedUserAsync(db, tenant, accountOrg);

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            CreateLoginHandler(db, tenant, otherOrg).HandleAsync(Command(tenant, otherOrg), CancellationToken.None));

        Assert.Equal(AccountErrorCode.InvalidCredentials, ex.Code);
    }

    [Fact(DisplayName = "Tài khoản Platform (không tenant) không đăng nhập được App (yêu cầu 6)")]
    public async Task HandleAsync_rejects_platform_account()
    {
        var tenant = Guid.NewGuid();
        var org = Guid.NewGuid();
        await using var db = CreateDb();
        var user = new User { Id = Guid.NewGuid(), UserName = "sampleuser", NormalizedUserName = "SAMPLEUSER" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "correct-password");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<BusinessException>(() =>
            CreateLoginHandler(db, tenant, org).HandleAsync(Command(tenant, org), CancellationToken.None));

        Assert.Equal(AccountErrorCode.InvalidCredentials, ex.Code);
    }

    [Fact(DisplayName = "Làm mới phiên: token mới mang tenant + org_id của hồ sơ tài khoản, refresh token cũ bị thu hồi (D2)")]
    public async Task Refresh_reissues_scope_from_account_and_rotates_token()
    {
        var tenantId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        await using var db = CreateDb();
        var user = await SeedUserAsync(db, tenantId, orgId);
        var refreshToken = await IssueRefreshTokenAsync(db, user.Id);
        var handler = CreateRefreshHandler(db, new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.None));

        var result = await handler.HandleAsync(new AppRefreshTokenCommand { RefreshToken = refreshToken }, CancellationToken.None);
        var identity = await ValidateAsync(result.AccessToken);

        Assert.Equal(AccessTokenRealm.App, identity.FindFirst(AccessTokenRealm.ClaimType)?.Value);
        Assert.Equal(tenantId.ToString(), identity.FindFirst(ClaimTypes.GroupSid)?.Value);
        Assert.Equal(orgId.ToString(), identity.FindFirst(AccessTokenClaims.OrgId)?.Value);
        Assert.Null(identity.FindFirst(AccessTokenClaims.AccessMode));
        Assert.NotEqual(refreshToken, result.RefreshToken);
        await Assert.ThrowsAsync<BusinessException>(() =>
            handler.HandleAsync(new AppRefreshTokenCommand { RefreshToken = refreshToken }, CancellationToken.None));
    }

    private static AppLoginCommand Command(Guid tenantId, Guid orgId) => new()
    {
        TenantId = tenantId,
        OrgId = orgId,
        UserName = "sampleuser",
        Password = "correct-password",
    };

    /// <summary>Handler với catalog có sẵn <paramref name="tenantId"/> và <paramref name="orgId"/> thuộc tenant đó.</summary>
    private static AppLoginCommandHandler CreateLoginHandler(AppLoginTestDbContext db, Guid tenantId, Guid orgId)
    {
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantDescriptor { Id = tenantId, Code = "T", Name = "T" });
        var orgs = new Mock<IOrgCatalog>();
        orgs.Setup(catalog => catalog.GetAsync(orgId, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrgDescriptor { Id = orgId, TenantId = tenantId, Code = "O", Name = "O" });
        var store = new Mock<IAppIdentityStore>();
        store.Setup(item => item.DbContext).Returns(db);
        return new AppLoginCommandHandler(
            tenants.Object,
            orgs.Object,
            store.Object,
            new PasswordHasher<User>(),
            CreateIssuer(),
            new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.None),
            new CurrentTenantAccessor(), Options.Create(new IdentityOptions()),
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());
    }

    private static async Task<ClaimsIdentity> LoginAsync(
        Guid tenantId,
        Guid orgId,
        IConfiguration configuration,
        ICatalogLockReader? locks = null,
        string password = "correct-password")
    {
        await using var db = CreateDb();
        await SeedUserAsync(db, tenantId, orgId);

        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.GetByIdAsync(tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TenantDescriptor { Id = tenantId, Code = "T1", Name = "T1" });
        var orgs = new Mock<IOrgCatalog>();
        orgs.Setup(catalog => catalog.GetAsync(orgId, tenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrgDescriptor { Id = orgId, TenantId = tenantId, Code = "default", Name = "Default" });
        var store = new Mock<IAppIdentityStore>();
        store.Setup(item => item.DbContext).Returns(db);

        var handler = new AppLoginCommandHandler(
            tenants.Object,
            orgs.Object,
            store.Object,
            new PasswordHasher<User>(),
            CreateIssuer(configuration),
            locks ?? new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.None),
            new CurrentTenantAccessor(), Options.Create(new IdentityOptions()),
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());
        var result = await handler.HandleAsync(
            new AppLoginCommand
            {
                TenantId = tenantId,
                OrgId = orgId,
                UserName = "sampleuser",
                Password = password,
            },
            CancellationToken.None);

        return await ValidateAsync(result.AccessToken);
    }

    private static async Task<ClaimsIdentity> ValidateAsync(string accessToken)
    {
        var validation = await new JsonWebTokenHandler { MapInboundClaims = true }.ValidateTokenAsync(
            accessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            });
        Assert.True(validation.IsValid, validation.Exception?.Message);
        return validation.ClaimsIdentity;
    }

    private static AppLoginTestDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<AppLoginTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<User> SeedUserAsync(AppLoginTestDbContext db, Guid tenantId, Guid orgId)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            UserName = "sampleuser",
            NormalizedUserName = "SAMPLEUSER",
            TenantId = tenantId,
            OrgId = orgId,
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, "correct-password");
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Refresh token thô — lưu hash như <c>AppRefreshTokens</c> (SHA-256 hex).</summary>
    private static async Task<string> IssueRefreshTokenAsync(AppLoginTestDbContext db, Guid userId)
    {
        var refreshToken = Guid.NewGuid().ToString("N");
        db.Set<UserRefreshToken>().Add(new UserRefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken))),
            CreatedAtUtc = DateTime.UtcNow,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(1),
        });
        await db.SaveChangesAsync();
        return refreshToken;
    }

    private static AppRefreshTokenCommandHandler CreateRefreshHandler(AppLoginTestDbContext db, ICatalogLockReader locks)
    {
        var store = new Mock<IAppIdentityStore>();
        store.Setup(item => item.DbContext).Returns(db);
        return new AppRefreshTokenCommandHandler(
            store.Object, CreateIssuer(), locks,
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());
    }

    private sealed class FixedLockReader(CatalogLockLevel tenant, CatalogLockLevel org) : ICatalogLockReader
    {
        public Task<CatalogLockState> GetAsync(Guid tenantId, Guid? orgId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CatalogLockState(tenant, org));
    }

    private static AccountAccessTokenIssuer CreateIssuer(IConfiguration? configuration = null)
    {
        var option = new AuthenticationJwtOption { IssuerSigningKeys = [SigningKey] };
        var monitor = new Mock<IOptionsMonitor<AuthenticationJwtOption>>();
        monitor.Setup(item => item.Get("Bearer")).Returns(option);
        return new AccountAccessTokenIssuer(monitor.Object, configuration ?? CreateConfiguration());
    }

    private static IConfiguration CreateConfiguration(string? tenantClaimName = null) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(tenantClaimName is null
                ? []
                : new Dictionary<string, string?> { ["TenantClaimName"] = tenantClaimName })
            .Build();

    private sealed class AppLoginTestDbContext(DbContextOptions<AppLoginTestDbContext> options)
        : IdentityDbContextBase(options);
}
