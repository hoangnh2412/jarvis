namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>Quy tắc lọc mã quyền shell <c>Platform.*</c> — danh sách đầy đủ lấy từ <see cref="IPermissionCatalogProvider"/>.</summary>
public static class PlatformPermissionCodes
{
    public static bool IsPlatformCode(string? code) =>
        !string.IsNullOrWhiteSpace(code)
        && code.StartsWith("Platform.", StringComparison.Ordinal);
}