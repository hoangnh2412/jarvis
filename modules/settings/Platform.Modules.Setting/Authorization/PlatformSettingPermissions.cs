using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.Setting.Authorization;

/// <summary>Quyền cấu hình chung của site Platform (<c>/platform/settings</c>) — ADR 2026-11-19 realm-scope-lock D6.</summary>
[Display(Name = "Platform", Description = "Setting", Order = 30)]
public sealed class PlatformSettingPermissions : IPermissionDefinition
{
    [Display(Description = "Xem cấu hình Platform", GroupName = "Setting", Order = 30)]
    public const string View = "Platform.Setting.View";

    [Display(Description = "Sửa cấu hình Platform", GroupName = "Setting", Order = 31)]
    public const string Manage = "Platform.Setting.Manage";
}
