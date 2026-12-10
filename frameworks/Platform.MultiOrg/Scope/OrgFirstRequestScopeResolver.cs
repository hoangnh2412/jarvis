using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.Authorization.Abstractions;
using Platform.DDD.Domain.Shared.Enums;
using Platform.MultiOrg.DataStorages;

namespace Platform.MultiOrg.Scope;

/// <summary>
/// Phạm vi request theo ADR 2026-11-19 realm-scope-lock D2. Chỉ áp cho phiên App (<c>realm=app</c>):
/// <list type="bullet">
/// <item>TH1 — không header: tenant/org trong token.</item>
/// <item>TH2 — <c>X-Tenant-Id</c> + <c>X-Org-Id</c>: tenant là tenant trong token hoặc tenant con; org thuộc tenant đó.</item>
/// <item>TH3 — chỉ <c>X-Tenant-Id</c>: 403 <see cref="ScopeErrorCode.OrgRequired"/>.</item>
/// <item>TH4 — chỉ <c>X-Org-Id</c>: org thuộc tenant trong token.</item>
/// </list>
/// Header trùng phiên xử lý như TH1 (không tra khoá). Mọi sai phạm vi trả chung <see cref="ScopeErrorCode.OutOfScope"/>.
/// Đích khác phiên (TH2/TH4): kiểm thuộc phạm vi trước, kiểm khoá sau (D4) — khoá đọc-ghi ⇒ <see cref="ScopeErrorCode.TargetLocked"/>;
/// khoá ghi ⇒ request chỉ đọc.
/// Chưa đăng nhập, phiên Platform hoặc danh tính máy: không có phạm vi (<see cref="RequestScopeResolution.Empty"/>).
/// Tenant/org luôn lấy từ token, không đọc domain / query cho request đã đăng nhập.
/// </summary>
public sealed class OrgFirstRequestScopeResolver(
    IHttpContextAccessor httpContextAccessor,
    ICurrentOrgAccessor currentOrgAccessor,
    ICurrentTenantAccessor currentTenantAccessor,
    IOrgTenantScopeValidator orgTenantScopeValidator,
    IConfiguration configuration,
    ITenantScopeTree? tenantScopeTree = null,
    ICatalogLockReader? lockReader = null,
    IPermissionProvider? permissionProvider = null,
    ILogger<OrgFirstRequestScopeResolver>? logger = null) : IRequestScopeResolver
{
    public const string TenantHeaderName = "X-Tenant-Id";

    private readonly string _tenantClaimName = configuration.GetValue<string>("TenantClaimName") ?? ClaimTypes.GroupSid;

    private RequestScopeResolution? _cached;

    public async Task<RequestScopeResolution> ResolveAsync(CancellationToken cancellationToken = default)
    {
        if (_cached is { } cached)
            return cached;

        cancellationToken.ThrowIfCancellationRequested();

        if (currentOrgAccessor.OrgId is Guid ambientOrg
            && currentTenantAccessor.TenantId is Guid ambientTenant
            && ambientOrg != Guid.Empty
            && ambientTenant != Guid.Empty)
        {
            return Cache(RequestScopeResolution.Allowed(ambientOrg, ambientTenant));
        }

        var ctx = httpContextAccessor.HttpContext;
        if (ctx is null)
            return Cache(RequestScopeResolution.Forbidden);

        if (!AccessTokenRealm.IsApp(ctx.User))
            return Cache(RequestScopeResolution.Empty);

        var tokenTenant = ParseGuid(ctx.User.FindFirstValue(_tenantClaimName));
        var tokenOrg = AccessTokenClaims.GetOrgId(ctx.User);
        if (tokenTenant is not Guid sessionTenant || tokenOrg is not Guid sessionOrg)
            return Cache(RequestScopeResolution.Denied(ScopeErrorCode.SessionScopeMissing, StatusCodes.Status401Unauthorized));

        var readOnly = AccessTokenClaims.IsReadOnly(ctx.User);
        var hasTenantHeader = HasHeader(ctx, TenantHeaderName);
        var hasOrgHeader = HasHeader(ctx, HeaderOrgIdResolver.HeaderName);

        if (!hasTenantHeader && !hasOrgHeader)
            return Cache(RequestScopeResolution.Allowed(sessionOrg, sessionTenant, readOnly));

        if (!hasOrgHeader)
            return Cache(RequestScopeResolution.Denied(ScopeErrorCode.OrgRequired));

        var targetOrg = ParseGuid(HeaderValue(ctx, HeaderOrgIdResolver.HeaderName));
        var targetTenant = hasTenantHeader ? ParseGuid(HeaderValue(ctx, TenantHeaderName)) : sessionTenant;
        if (targetOrg is not Guid orgId || targetTenant is not Guid tenantId)
            return Cache(RequestScopeResolution.Forbidden);

        if (orgId == sessionOrg && tenantId == sessionTenant)
            return Cache(RequestScopeResolution.Allowed(sessionOrg, sessionTenant, readOnly));

        // Cache trước khi tra catalog để UoW / store không gọi lại ResolveAsync đệ quy khi mở DB.
        _cached = RequestScopeResolution.Allowed(orgId, tenantId, readOnly);
        try
        {
            if (tenantId != sessionTenant)
            {
                // TH2: chuyển sang tenant con — kiểm cây trước.
                var inTree = tenantScopeTree is not null
                    && await tenantScopeTree.IsSameOrDescendantAsync(sessionTenant, tenantId, cancellationToken).ConfigureAwait(false);
                if (!inTree)
                    return Cache(RequestScopeResolution.Forbidden);

                // IAM-BR-006: chuyển tenant con cần quyền Tenant.SwitchChild.
                if (!await HasContextSwitchPermissionAsync(ctx.User, "Tenant.SwitchChild", cancellationToken).ConfigureAwait(false))
                    return Cache(RequestScopeResolution.Forbidden);
            }

            await orgTenantScopeValidator
                .ValidateOrgBelongsToTenantAsync(orgId, tenantId, cancellationToken)
                .ConfigureAwait(false);

            // IAM-BR-006: truy cập org trong tenant con cần thêm Tenant.AccessChildOrg.
            // Org cùng tenant đăng nhập (TH4) không cần quyền này.
            if (tenantId != sessionTenant
                && !await HasContextSwitchPermissionAsync(ctx.User, "Tenant.AccessChildOrg", cancellationToken).ConfigureAwait(false))
            {
                return Cache(RequestScopeResolution.Forbidden);
            }

            if (lockReader is null)
                return _cached.Value;

            // Ngoại lệ có chủ ý của D4: đích không có trong phiên nên tra khoá mỗi request.
            var target = await lockReader.GetAsync(tenantId, orgId, cancellationToken).ConfigureAwait(false);
            if (target.Effective == CatalogLockLevel.ReadWrite)
                return Cache(RequestScopeResolution.Denied(ScopeErrorCode.TargetLocked));

            var targetReadOnly = target.Effective == CatalogLockLevel.Write;
            return Cache(RequestScopeResolution.Allowed(orgId, tenantId, readOnly || targetReadOnly));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fail-closed: không xác minh được phạm vi / khoá thì từ chối; ghi log để sự cố DB không bị nhìn nhầm là lỗi quyền.
            logger?.LogWarning(ex, "Scope check failed for org {OrgId} in tenant {TenantId}; request denied.", orgId, tenantId);
            return Cache(RequestScopeResolution.Forbidden);
        }
    }

    private RequestScopeResolution Cache(RequestScopeResolution resolution)
    {
        _cached = resolution;
        return resolution;
    }

    private static bool HasHeader(HttpContext ctx, string name) =>
        !string.IsNullOrWhiteSpace(HeaderValue(ctx, name));

    private static string? HeaderValue(HttpContext ctx, string name) =>
        ctx.Request.Headers.TryGetValue(name, out var raw) ? raw.ToString() : null;

    private static Guid? ParseGuid(string? raw) =>
        Guid.TryParse(raw, out var id) && id != Guid.Empty ? id : null;

    /// <summary>
    /// Kiểm quyền chuyển ngữ cảnh. Không có <see cref="IPermissionProvider"/> thì cho qua (backward-compatible).
    /// IAM-BR-007: quyền lấy từ HOME tenant (phiên đăng nhập).
    /// </summary>
    private async Task<bool> HasContextSwitchPermissionAsync(
        ClaimsPrincipal principal,
        string permission,
        CancellationToken cancellationToken)
    {
        if (permissionProvider is null)
            return true;

        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var uid) || uid == Guid.Empty)
            return false;

        return await permissionProvider.HasPermissionAsync(uid, permission, cancellationToken).ConfigureAwait(false);
    }
}
