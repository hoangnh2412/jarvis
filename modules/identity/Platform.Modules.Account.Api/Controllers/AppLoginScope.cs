using Microsoft.AspNetCore.Http;
using Platform.DDD.Domain.DataStorages;

namespace Platform.Modules.Account.Api.Controllers;

/// <summary>
/// Tenant / org cho đăng nhập App (ADR 2026-11-19 realm-scope-lock D2):
/// tenant theo domain → header <c>X-Tenant-Id</c> → query <c>tenantId</c>; org từ header <c>X-Org-Id</c>.
/// Chỉ dùng để tìm tài khoản — phiên luôn lấy tenant/org từ hồ sơ tài khoản.
/// </summary>
public static class AppLoginScope
{
    public const string TenantHeader = "X-Tenant-Id";
    public const string OrgHeader = "X-Org-Id";
    public const string TenantQuery = "tenantId";

    public static async Task<(Guid? TenantId, Guid? OrgId)> ResolveAsync(
        HttpRequest request,
        ITenantDomainLookup? domainLookup,
        CancellationToken cancellationToken)
    {
        Guid? tenantId = null;
        var host = request.Host.Host;
        if (domainLookup is not null && !string.IsNullOrWhiteSpace(host))
            tenantId = await domainLookup.ResolveTenantIdByHostAsync(host, cancellationToken).ConfigureAwait(false);

        tenantId ??= Parse(request.Headers[TenantHeader].ToString());
        tenantId ??= Parse(request.Query[TenantQuery].ToString());
        return (tenantId, Parse(request.Headers[OrgHeader].ToString()));
    }

    private static Guid? Parse(string? raw) =>
        Guid.TryParse(raw, out var id) && id != Guid.Empty ? id : null;
}
