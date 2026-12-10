using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.Setting.Authorization;

/// <summary>Quyền cấu hình riêng Org (<c>/org/settings</c>) — SET-BR-016.</summary>
[Display(Name = "Org", Description = "Setting", Order = 32)]
public sealed class OrgSettingPermissions : IPermissionDefinition
{
    [Display(Description = "Xem cấu hình Org", GroupName = "Setting", Order = 34)]
    public const string View = "Org.Setting.View";

    [Display(Description = "Sửa cấu hình Org", GroupName = "Setting", Order = 35)]
    public const string Manage = "Org.Setting.Manage";
}
