using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.MultiOrg;
using Platform.MultiOrg.Middleware;
using Platform.Multitenancy;

namespace UnitTest.MultiOrg;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D2 (T7): middleware phạm vi trả đúng status + body <c>code</c> khi từ chối,
/// và gán org/tenant (kèm cờ chỉ đọc) cho request được phép. Yêu cầu 9: truy vấn đúng Org của tài khoản.
/// </summary>
public sealed class MultiOrgMiddlewareTests
{
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();

    public static TheoryData<string, int> DeniedCases => new()
    {
        { ScopeErrorCode.SessionScopeMissing, StatusCodes.Status401Unauthorized },
        { ScopeErrorCode.OutOfScope, StatusCodes.Status403Forbidden },
        { ScopeErrorCode.OrgRequired, StatusCodes.Status403Forbidden },
        { ScopeErrorCode.TargetLocked, StatusCodes.Status403Forbidden },
    };

    [Theory(DisplayName = "Bị từ chối: status + body có mã 970xx, không chạy tiếp pipeline")]
    [MemberData(nameof(DeniedCases))]
    public async Task Denied_scope_writes_coded_body(string code, int status)
    {
        var context = NewContext();
        var nextCalled = false;

        await new MultiOrgMiddleware(_ =>
            {
                nextCalled = true;
                return Task.CompletedTask;
            })
            .InvokeAsync(context, new FixedResolver(RequestScopeResolution.Denied(code, status)), new CurrentOrgAccessor(), new CurrentTenantAccessor());

        Assert.False(nextCalled);
        Assert.Equal(status, context.Response.StatusCode);
        Assert.EndsWith(code, ReadCode(context));
    }

    [Fact(DisplayName = "Forbidden mặc định dùng mã chung 97002")]
    public async Task Default_forbidden_uses_out_of_scope_code()
    {
        var context = NewContext();

        await new MultiOrgMiddleware(_ => Task.CompletedTask)
            .InvokeAsync(context, new FixedResolver(RequestScopeResolution.Forbidden), new CurrentOrgAccessor(), new CurrentTenantAccessor());

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.EndsWith(ScopeErrorCode.OutOfScope, ReadCode(context));
    }

    [Fact(DisplayName = "Được phép: org/tenant ambient trong request, trả lại sau request")]
    public async Task Allowed_scope_sets_ambient_org_and_tenant()
    {
        var context = NewContext();
        var orgs = new CurrentOrgAccessor();
        var tenants = new CurrentTenantAccessor();
        (Guid? Org, Guid? Tenant, bool ReadOnly) seen = default;

        await new MultiOrgMiddleware(ctx =>
            {
                seen = (orgs.OrgId, tenants.TenantId, RequestReadOnly.IsReadOnly(ctx));
                return Task.CompletedTask;
            })
            .InvokeAsync(context, new FixedResolver(RequestScopeResolution.Allowed(OrgId, TenantId)), orgs, tenants);

        Assert.Equal((OrgId, TenantId, false), seen);
        Assert.Null(orgs.OrgId);
        Assert.Null(tenants.TenantId);
    }

    [Fact(DisplayName = "Được phép nhưng chỉ đọc (đích khoá ghi): đánh dấu request chỉ đọc")]
    public async Task Allowed_read_only_scope_marks_request()
    {
        var context = NewContext();
        var readOnly = false;

        await new MultiOrgMiddleware(ctx =>
            {
                readOnly = RequestReadOnly.IsReadOnly(ctx);
                return Task.CompletedTask;
            })
            .InvokeAsync(context, new FixedResolver(RequestScopeResolution.Allowed(OrgId, TenantId, isReadOnly: true)), new CurrentOrgAccessor(), new CurrentTenantAccessor());

        Assert.True(readOnly);
    }

    [Fact(DisplayName = "Không có phạm vi (chưa đăng nhập / Platform): chạy tiếp, không gán org/tenant")]
    public async Task Empty_scope_passes_through_without_ambient()
    {
        var context = NewContext();
        var orgs = new CurrentOrgAccessor();
        var tenants = new CurrentTenantAccessor();
        var nextCalled = false;

        await new MultiOrgMiddleware(_ =>
            {
                nextCalled = true;
                Assert.Null(orgs.OrgId);
                Assert.Null(tenants.TenantId);
                return Task.CompletedTask;
            })
            .InvokeAsync(context, new FixedResolver(RequestScopeResolution.Empty), orgs, tenants);

        Assert.True(nextCalled);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
    }

    private static DefaultHttpContext NewContext() => new() { Response = { Body = new MemoryStream() } };

    private static string ReadCode(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = JsonDocument.Parse(context.Response.Body);
        return document.RootElement.GetProperty("code").GetString() ?? string.Empty;
    }

    private sealed class FixedResolver(RequestScopeResolution resolution) : IRequestScopeResolver
    {
        public Task<RequestScopeResolution> ResolveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(resolution);
    }
}
