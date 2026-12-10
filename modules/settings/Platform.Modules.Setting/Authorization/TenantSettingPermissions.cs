using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.Setting.Authorization;

/// <summary>Quyền cấu hình riêng tenant (<c>/settings</c>) — SET-BR-016.</summary>
[Display(Name = "Tenant", Description = "Setting", Order = 31)]
public sealed class TenantSettingPermissions : IPermissionDefinition
{
    [Display(Description = "Xem cấu hình Tenant", GroupName = "Setting", Order = 32)]
    public const string View = "Tenant.Setting.View";

    [Display(Description = "Sửa cấu hình Tenant", GroupName = "Setting", Order = 33)]
    public const string Manage = "Tenant.Setting.Manage";
}
