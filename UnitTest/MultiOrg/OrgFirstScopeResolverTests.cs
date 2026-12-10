using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.MultiOrg;
using Platform.MultiOrg.DataStorages;
using Platform.MultiOrg.Scope;
using Platform.Multitenancy;

namespace UnitTest.MultiOrg;

/// <summary>ADR 2026-11-19 realm-scope-lock D2 (T5, T7): phạm vi lấy từ token, đổi theo TH1–TH4.</summary>
public sealed class OrgFirstScopeResolverTests
{
    private static readonly Guid SessionTenant = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SessionOrg = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ChildTenant = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid SiblingTenant = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid OtherOrg = Guid.Parse("55555555-5555-5555-5555-555555555555");

    [Fact]
    public async Task Anonymous_request_has_no_scope()
    {
        var scope = await CreateResolver(new DefaultHttpContext()).ResolveAsync();

        Assert.False(scope.IsForbidden);
        Assert.False(scope.IsAllowed);
    }

    [Fact]
    public async Task Platform_realm_ignores_scope_headers()
    {
        var ctx = Context(AccessTokenRealm.Platform, headerTenant: SessionTenant, headerOrg: SessionOrg, useSessionDefaults: false);

        var scope = await CreateResolver(ctx).ResolveAsync();

        Assert.False(scope.IsForbidden);
        Assert.False(scope.IsAllowed);
    }

    [Fact]
    public async Task App_token_without_scope_claims_is_401()
    {
        var scope = await CreateResolver(Context(AccessTokenRealm.App, useSessionDefaults: false)).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.SessionScopeMissing, scope.ErrorCode);
        Assert.Equal(StatusCodes.Status401Unauthorized, scope.StatusCode);
    }

    [Fact]
    public async Task TH1_no_headers_uses_token_scope()
    {
        var scope = await CreateResolver(Context()).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.Equal(SessionOrg, scope.OrgId);
        Assert.Equal(SessionTenant, scope.TenantId);
        Assert.False(scope.IsReadOnly);
    }

    [Fact]
    public async Task TH1_readonly_claim_marks_scope_readonly()
    {
        var scope = await CreateResolver(Context(readOnly: true)).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.True(scope.IsReadOnly);
    }

    [Fact]
    public async Task Headers_equal_to_session_behave_as_TH1_without_lookup()
    {
        var validator = new RecordingValidator();
        var locks = new FixedLockReader(CatalogLockLevel.ReadWrite, CatalogLockLevel.ReadWrite);
        var ctx = Context(headerTenant: SessionTenant, headerOrg: SessionOrg);

        var scope = await CreateResolver(ctx, validator, locks).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.False(scope.IsReadOnly);
        Assert.Equal(0, validator.Calls);
        Assert.Equal(0, locks.Calls);
    }

    [Fact(DisplayName = "TH4 đích khoá đọc-ghi → 403 97005 (D4)")]
    public async Task TH4_target_read_write_locked_is_target_locked()
    {
        var locks = new FixedLockReader(CatalogLockLevel.None, CatalogLockLevel.ReadWrite);

        var scope = await CreateResolver(Context(headerOrg: OtherOrg), lockReader: locks).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.TargetLocked, scope.ErrorCode);
        Assert.Equal(StatusCodes.Status403Forbidden, scope.StatusCode);
        Assert.Equal((SessionTenant, (Guid?)OtherOrg), locks.Last);
    }

    [Fact(DisplayName = "TH4 đích khoá ghi → request chỉ đọc (D4)")]
    public async Task TH4_target_write_locked_is_read_only()
    {
        var locks = new FixedLockReader(CatalogLockLevel.Write, CatalogLockLevel.None);

        var scope = await CreateResolver(Context(headerOrg: OtherOrg), lockReader: locks).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.Equal(OtherOrg, scope.OrgId);
        Assert.True(scope.IsReadOnly);
    }

    [Fact(DisplayName = "TH2 tenant con khoá đọc-ghi → 97005; sai phạm vi vẫn 97002 trước khi tra khoá")]
    public async Task TH2_scope_is_checked_before_lock()
    {
        var locks = new FixedLockReader(CatalogLockLevel.ReadWrite, CatalogLockLevel.None);

        var locked = await CreateResolver(Context(headerTenant: ChildTenant, headerOrg: OtherOrg), lockReader: locks)
            .ResolveAsync();
        var outOfScope = await CreateResolver(Context(headerTenant: SiblingTenant, headerOrg: OtherOrg), lockReader: locks)
            .ResolveAsync();

        Assert.Equal(ScopeErrorCode.TargetLocked, locked.ErrorCode);
        Assert.Equal(ScopeErrorCode.OutOfScope, outOfScope.ErrorCode);
        Assert.Equal(1, locks.Calls);
    }

    [Fact]
    public async Task TH2_child_tenant_and_org_in_it_is_allowed()
    {
        var ctx = Context(headerTenant: ChildTenant, headerOrg: OtherOrg);

        var scope = await CreateResolver(ctx).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.Equal(OtherOrg, scope.OrgId);
        Assert.Equal(ChildTenant, scope.TenantId);
    }

    [Fact]
    public async Task TH2_sibling_or_parent_tenant_is_out_of_scope()
    {
        var ctx = Context(headerTenant: SiblingTenant, headerOrg: OtherOrg);

        var scope = await CreateResolver(ctx).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OutOfScope, scope.ErrorCode);
    }

    [Fact]
    public async Task TH2_org_not_in_target_tenant_is_out_of_scope_with_same_code()
    {
        var ctx = Context(headerTenant: ChildTenant, headerOrg: OtherOrg);

        var scope = await CreateResolver(ctx, new ThrowingValidator()).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OutOfScope, scope.ErrorCode);
        Assert.Equal(StatusCodes.Status403Forbidden, scope.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TH3_only_tenant_header_is_403_even_when_equal_to_session(bool sameTenant)
    {
        var ctx = Context(headerTenant: sameTenant ? SessionTenant : ChildTenant);

        var scope = await CreateResolver(ctx).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OrgRequired, scope.ErrorCode);
    }

    [Fact]
    public async Task TH4_org_in_session_tenant_is_allowed()
    {
        var validator = new RecordingValidator();

        var scope = await CreateResolver(Context(headerOrg: OtherOrg), validator).ResolveAsync();

        Assert.True(scope.IsAllowed);
        Assert.Equal(OtherOrg, scope.OrgId);
        Assert.Equal(SessionTenant, scope.TenantId);
        Assert.Equal((OtherOrg, SessionTenant), validator.Last);
    }

    [Fact]
    public async Task TH4_org_outside_session_tenant_is_out_of_scope()
    {
        var scope = await CreateResolver(Context(headerOrg: OtherOrg), new ThrowingValidator()).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OutOfScope, scope.ErrorCode);
    }

    [Fact]
    public async Task Malformed_header_is_out_of_scope()
    {
        var ctx = Context();
        ctx.Request.Headers[HeaderOrgIdResolver.HeaderName] = "not-a-guid";

        var scope = await CreateResolver(ctx).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OutOfScope, scope.ErrorCode);
    }

    private static DefaultHttpContext Context(
        string realm = AccessTokenRealm.App,
        Guid? tenant = null,
        Guid? org = null,
        Guid? headerTenant = null,
        Guid? headerOrg = null,
        bool readOnly = false,
        bool useSessionDefaults = true)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(AccessTokenRealm.ClaimType, realm),
        };
        var claimTenant = useSessionDefaults ? tenant ?? SessionTenant : tenant;
        var claimOrg = useSessionDefaults ? org ?? SessionOrg : org;
        if (claimTenant is Guid t)
            claims.Add(new Claim(ClaimTypes.GroupSid, t.ToString()));
        if (claimOrg is Guid o)
            claims.Add(new Claim(AccessTokenClaims.OrgId, o.ToString()));
        if (readOnly)
            claims.Add(new Claim(AccessTokenClaims.AccessMode, AccessTokenClaims.ReadOnlyMode));

        var ctx = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };
        if (headerTenant is Guid ht)
            ctx.Request.Headers[OrgFirstRequestScopeResolver.TenantHeaderName] = ht.ToString();
        if (headerOrg is Guid ho)
            ctx.Request.Headers[HeaderOrgIdResolver.HeaderName] = ho.ToString();
        return ctx;
    }

    [Fact(DisplayName = "Tra khoá đích lỗi (sự cố DB) → fail-closed 403 97002, không cho qua")]
    public async Task Lock_lookup_failure_is_fail_closed()
    {
        var scope = await CreateResolver(Context(headerOrg: OtherOrg), lockReader: new ThrowingLockReader()).ResolveAsync();

        Assert.True(scope.IsForbidden);
        Assert.Equal(ScopeErrorCode.OutOfScope, scope.ErrorCode);
    }

    [Fact(DisplayName = "TH2 sang tenant con: org được đổi theo header, tenant là tenant con (yêu cầu 9)")]
    public async Task TH2_child_tenant_switch_resolves_target_scope_once()
    {
        var validator = new RecordingValidator();
        var resolver = CreateResolver(Context(headerTenant: ChildTenant, headerOrg: OtherOrg), validator);

        var first = await resolver.ResolveAsync();
        var second = await resolver.ResolveAsync();

        Assert.Equal((OtherOrg, ChildTenant), (first.OrgId!.Value, first.TenantId!.Value));
        Assert.Equal(first, second);
        Assert.Equal(1, validator.Calls);
    }

    private sealed class ThrowingLockReader : ICatalogLockReader
    {
        public Task<CatalogLockState> GetAsync(Guid tenantId, Guid? orgId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("database unavailable");
    }

    private static OrgFirstRequestScopeResolver CreateResolver(
        HttpContext httpContext,
        IOrgTenantScopeValidator? validator = null,
        ICatalogLockReader? lockReader = null) =>
        new(
            new HttpContextAccessor { HttpContext = httpContext },
            new CurrentOrgAccessor(),
            new CurrentTenantAccessor(),
            validator ?? new RecordingValidator(),
            new ConfigurationBuilder().Build(),
            new ChildOnlyTree(),
            lockReader);

    private sealed class FixedLockReader(CatalogLockLevel tenant, CatalogLockLevel org) : ICatalogLockReader
    {
        public int Calls { get; private set; }

        public (Guid Tenant, Guid? Org)? Last { get; private set; }

        public Task<CatalogLockState> GetAsync(Guid tenantId, Guid? orgId, CancellationToken cancellationToken = default)
        {
            Calls++;
            Last = (tenantId, orgId);
            return Task.FromResult(new CatalogLockState(tenant, org));
        }
    }

    /// <summary>Cây: <see cref="SessionTenant"/> → <see cref="ChildTenant"/>; <see cref="SiblingTenant"/> ngoài cây.</summary>
    private sealed class ChildOnlyTree : ITenantScopeTree
    {
        public Task<bool> IsSameOrDescendantAsync(Guid rootTenantId, Guid tenantId, CancellationToken cancellationToken = default) =>
            Task.FromResult(rootTenantId == tenantId || (rootTenantId == SessionTenant && tenantId == ChildTenant));
    }

    private sealed class RecordingValidator : IOrgTenantScopeValidator
    {
        public int Calls { get; private set; }

        public (Guid Org, Guid Tenant)? Last { get; private set; }

        public Task ValidateOrgBelongsToTenantAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default)
        {
            Calls++;
            Last = (orgId, tenantId);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingValidator : IOrgTenantScopeValidator
    {
        public Task ValidateOrgBelongsToTenantAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("not in tenant");
    }
}
