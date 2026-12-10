namespace Platform.Modules.Setting.Services;

/// <summary>
/// Phạm vi cấu hình (SET-BR-001): Platform / Tenant / Org.
/// </summary>
public enum SettingScopeLevel
{
    /// <summary>Cấu hình chung nền tảng — áp toàn bộ hệ thống.</summary>
    Platform,

    /// <summary>Cấu hình riêng tenant — áp cho tenant đó và mọi Org bên trong (nếu Org chưa đặt riêng).</summary>
    Tenant,

    /// <summary>Cấu hình riêng tổ chức — chỉ áp cho Org đó.</summary>
    Org,
}
