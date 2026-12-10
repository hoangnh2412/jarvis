using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Platform.Authentication;
using Platform.DDD.Domain.DataStorages;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account.Api.Controllers;
using Platform.Multitenancy;
using Platform.Multitenancy.DataStorages;
using Platform.Tenants.Api.Controllers;
using Platform.Tenants.Api.Models;
using Platform.Tenants.Models;
using Platform.Tenants.Services;
using Microsoft.AspNetCore.Mvc;

namespace UnitTest.TenantCatalog;

/// <summary>ADR 2026-11-19 realm-scope-lock D2, D3 (T7, T8, T10): một nguồn tenant, cây tenant, đọc tenant phía App, đăng nhập.</summary>
public sealed class RealmScopeIsolationTests
{
    private static readonly Guid Root = Guid.NewGuid();
    private static readonly Guid Child = Guid.NewGuid();
    private static readonly Guid Other = Guid.NewGuid();

    // ---- TenantIdResolverFactory: phiên có realm không đọc header / query / host ----

    [Fact(DisplayName = "Phiên App: tenant lấy từ claim, bỏ qua header X-Tenant-Id")]
    public async Task App_session_ignores_tenant_header()
    {
        var context = HttpContextWith(AccessTokenRealm.App, claimTenant: Root, headerTenant: Other);

        var tenant = await CreateFactory(context).GetTenantIdAsync();

        Assert.Equal(Root, tenant);
    }

    [Fact(DisplayName = "Phiên App: tenant ambient (phạm vi đã kiểm) thắng claim")]
    public async Task App_session_prefers_checked_scope()
    {
        var context = HttpContextWith(AccessTokenRealm.App, claimTenant: Root, headerTenant: Other);
        var accessor = new CurrentTenantAccessor();
        using var _ = accessor.BeginScope(Child);

        var tenant = await CreateFactory(context, accessor).GetTenantIdAsync();

        Assert.Equal(Child, tenant);
    }

    [Fact(DisplayName = "Phiên Platform: không có tenant dù gửi header")]
    public async Task Platform_session_has_no_tenant()
    {
        var context = HttpContextWith(AccessTokenRealm.Platform, claimTenant: null, headerTenant: Other);

        Assert.Null(await CreateFactory(context).GetTenantIdAsync());
    }

    [Fact(DisplayName = "Chưa đăng nhập: giữ chuỗi cũ (header) cho API công khai")]
    public async Task Anonymous_keeps_header_chain()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Tenant-Id"] = Other.ToString();

        Assert.Equal(Other, await CreateFactory(context).GetTenantIdAsync());
    }

    // ---- TenantCatalogScopeTree ----

    [Theory(DisplayName = "Cây tenant: chính nó và con thuộc cây; anh em / không tồn tại thì không")]
    [InlineData("root", true)]
    [InlineData("child", true)]
    [InlineData("other", false)]
    public async Task Scope_tree_contains_self_and_descendants(string target, bool expected)
    {
        var tree = new TenantCatalogScopeTree(Tenants().Object);
        var id = target switch { "root" => Root, "child" => Child, _ => Other };

        Assert.Equal(expected, await tree.IsSameOrDescendantAsync(Root, id));
    }

    [Fact(DisplayName = "Cây tenant: gốc không tồn tại → false, không ném lỗi")]
    public async Task Scope_tree_unknown_root_is_false()
    {
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.ListSubtreeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(Platform.Tenants.TenantErrorCode.NotFound));

        Assert.False(await new TenantCatalogScopeTree(tenants.Object).IsSameOrDescendantAsync(Guid.NewGuid(), Child));
    }

    // ---- /app/tenants (T10) ----

    [Fact(DisplayName = "/app/tenants/{id}: tenant ngoài cây → 404, trong cây → DTO không có connection string")]
    public async Task App_tenant_read_is_limited_to_tree()
    {
        var controller = new AppTenantController(Tenants().Object, new TenantCatalogScopeTree(Tenants().Object), CurrentTenant(Root), new Mock<IPlatformCatalogAdminProvisioner>().Object);

        await Assert.ThrowsAsync<NotFoundException>(() => controller.GetByIdAsync(Other, CancellationToken.None));
        var ok = Assert.IsType<OkObjectResult>(await controller.GetByIdAsync(Child, CancellationToken.None));
        Assert.Equal(Child, Assert.IsType<AppTenantDto>(ok.Value).Id);
        Assert.DoesNotContain(typeof(AppTenantDto).GetProperties(), property => property.Name == "ConnectionString");
    }

    // ---- Đăng nhập App: domain > header > query; org từ header (T8) ----

    [Fact(DisplayName = "Đăng nhập: domain thắng header thắng query")]
    public async Task Login_scope_priority()
    {
        var domainTenant = Guid.NewGuid();
        var headerTenant = Guid.NewGuid();
        var queryTenant = Guid.NewGuid();
        var org = Guid.NewGuid();

        var all = LoginRequest(headerTenant, queryTenant, org);
        Assert.Equal((domainTenant, org), await AppLoginScope.ResolveAsync(all.Request, new FixedDomain(domainTenant), CancellationToken.None));
        Assert.Equal((headerTenant, org), await AppLoginScope.ResolveAsync(all.Request, new FixedDomain(null), CancellationToken.None));

        var queryOnly = LoginRequest(null, queryTenant, org);
        Assert.Equal((queryTenant, org), await AppLoginScope.ResolveAsync(queryOnly.Request, null, CancellationToken.None));

        var none = LoginRequest(null, null, null);
        Assert.Equal(((Guid?)null, (Guid?)null), await AppLoginScope.ResolveAsync(none.Request, null, CancellationToken.None));
    }

    private static DefaultHttpContext LoginRequest(Guid? headerTenant, Guid? queryTenant, Guid? org)
    {
        var context = new DefaultHttpContext();
        context.Request.Host = new HostString("app.example.test");
        if (headerTenant is Guid tenant)
            context.Request.Headers[AppLoginScope.TenantHeader] = tenant.ToString();
        if (org is Guid orgId)
            context.Request.Headers[AppLoginScope.OrgHeader] = orgId.ToString();
        if (queryTenant is Guid query)
            context.Request.QueryString = new QueryString($"?{AppLoginScope.TenantQuery}={query}");
        return context;
    }

    private static Mock<ITenantManager> Tenants()
    {
        var root = new TenantDescriptor { Id = Root, Code = "ROOT", Name = "Root", ConnectionString = "secret" };
        var child = new TenantDescriptor { Id = Child, Code = "CHILD", Name = "Child", ParentId = Root, ConnectionString = "secret" };
        var other = new TenantDescriptor { Id = Other, Code = "OTHER", Name = "Other", ConnectionString = "secret" };
        var tenants = new Mock<ITenantManager>();
        tenants.Setup(manager => manager.ListSubtreeAsync(Root, It.IsAny<CancellationToken>())).ReturnsAsync([root, child]);
        tenants.Setup(manager => manager.GetByIdAsync(Child, It.IsAny<CancellationToken>())).ReturnsAsync(child);
        tenants.Setup(manager => manager.GetByIdAsync(Other, It.IsAny<CancellationToken>())).ReturnsAsync(other);
        return tenants;
    }

    private static ICurrentTenant<TenantCatalogProfile> CurrentTenant(Guid tenantId)
    {
        var current = new Mock<ICurrentTenant<TenantCatalogProfile>>();
        current.Setup(item => item.GetIdAsync(It.IsAny<CancellationToken>())).ReturnsAsync(tenantId);
        return current.Object;
    }

    private static DefaultHttpContext HttpContextWith(string realm, Guid? claimTenant, Guid? headerTenant)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(AccessTokenRealm.ClaimType, realm),
        };
        if (claimTenant is Guid tenant)
            claims.Add(new Claim(ClaimTypes.GroupSid, tenant.ToString()));

        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };
        if (headerTenant is Guid header)
            context.Request.Headers["X-Tenant-Id"] = header.ToString();
        return context;
    }

    private static TenantIdResolverFactory CreateFactory(HttpContext context, ICurrentTenantAccessor? accessor = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = context });
        services.AddSingleton(accessor ?? new CurrentTenantAccessor());
        services.AddKeyedScoped<ITenantIdResolver, HeaderTenantIdResolver>(nameof(HeaderTenantIdResolver));
        services.AddKeyedScoped<ITenantIdResolver, QueryTenantIdResolver>(nameof(QueryTenantIdResolver));
        services.AddKeyedScoped<ITenantIdResolver, UserTenantIdResolver>(nameof(UserTenantIdResolver));
        services.AddKeyedScoped<ITenantIdResolver, HostTenantIdResolver>(nameof(HostTenantIdResolver));
        return new TenantIdResolverFactory(services.BuildServiceProvider().CreateScope().ServiceProvider);
    }

    private sealed class FixedDomain(Guid? tenantId) : ITenantDomainLookup
    {
        public Task<Guid?> ResolveTenantIdByHostAsync(string host, CancellationToken cancellationToken = default) =>
            Task.FromResult(tenantId);
    }
}
