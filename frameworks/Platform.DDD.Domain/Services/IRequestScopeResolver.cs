using Platform.DDD.Domain.Shared.Enums;

namespace Platform.DDD.Domain.Services;

/// <summary>
/// Xác định working org + tenant của request: phiên App lấy từ token, đổi bằng header <c>X-Tenant-Id</c> / <c>X-Org-Id</c>
/// theo ADR 2026-11-19 realm-scope-lock D2.
/// </summary>
public interface IRequestScopeResolver
{
    Task<RequestScopeResolution> ResolveAsync(CancellationToken cancellationToken = default);
}

public readonly record struct RequestScopeResolution(Guid? OrgId, Guid? TenantId, bool IsForbidden)
{
    /// <summary>Mã lỗi khi <see cref="IsForbidden"/> (họ <c>970xx</c>).</summary>
    public string? ErrorCode { get; init; }

    /// <summary>HTTP status khi <see cref="IsForbidden"/>.</summary>
    public int StatusCode { get; init; }

    /// <summary>Request chỉ được đọc (phiên khoá ghi hoặc đích đổi sang đang khoá ghi).</summary>
    public bool IsReadOnly { get; init; }

    /// <summary>Sai phạm vi — một mã chung để không lộ tenant/org nào tồn tại.</summary>
    public static RequestScopeResolution Forbidden => Denied(ScopeErrorCode.OutOfScope);

    public static RequestScopeResolution Denied(string errorCode, int statusCode = 403) =>
        new(null, null, true) { ErrorCode = errorCode, StatusCode = statusCode };

    public static RequestScopeResolution Allowed(Guid orgId, Guid tenantId, bool isReadOnly = false) =>
        new(orgId, tenantId, false) { IsReadOnly = isReadOnly };

    public static RequestScopeResolution Empty => new(null, null, false);

    public bool IsAllowed => !IsForbidden && OrgId is { } o && o != Guid.Empty && TenantId is { } t && t != Guid.Empty;

    public bool HasOrg => IsAllowed;
}
