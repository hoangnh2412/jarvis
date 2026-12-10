namespace Platform.Modules.Setting.Services;

/// <summary>Mặc định ngoài HTTP (worker, test): luôn là cấu hình của tenant, không phải admin.</summary>
public sealed class TenantSettingScope : ISettingScope
{
    public SettingScopeLevel Level => SettingScopeLevel.Tenant;
    public Guid? OrgId => null;
    public bool IsAdmin => false;
}
