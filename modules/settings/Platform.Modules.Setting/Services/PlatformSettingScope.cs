namespace Platform.Modules.Setting.Services;

/// <summary>
/// Cột <c>TenantId</c> của setting không nhận null — cấu hình Platform dùng một mã tenant dành riêng,
/// không trùng tenant thật (Id tenant thật sinh ngẫu nhiên).
/// </summary>
public static class PlatformSettingScope
{
    public static readonly Guid TenantId = new("00000000-0000-0000-0000-0000000000ff");
}
