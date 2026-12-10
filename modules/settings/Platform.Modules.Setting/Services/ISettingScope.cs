namespace Platform.Modules.Setting.Services;

/// <summary>
/// Phạm vi cấu hình của request (SET-BR-001): Platform / Tenant / Org.
/// Mặc định là Tenant; host HTTP thay bằng bản đọc từ realm + org claim.
/// </summary>
public interface ISettingScope
{
    /// <summary>Phạm vi: Platform, Tenant hoặc Org.</summary>
    SettingScopeLevel Level { get; }

    /// <summary>OrgId khi <see cref="Level"/> = <see cref="SettingScopeLevel.Org"/>; null cho Platform/Tenant.</summary>
    Guid? OrgId { get; }

    /// <summary>True khi caller là Admin/TenantAdmin/OrgAdmin — bypass IsReadOnly (SET-BR-007).</summary>
    bool IsAdmin { get; }
}
