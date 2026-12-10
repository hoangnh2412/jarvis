using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

[Display(Name = "Platform", Description = "Vai trò nền tảng", Order = 40)]
public sealed class PlatformRolePermissions : IPermissionDefinition
{
    [Display(Description = "Mở menu vai trò nền tảng", GroupName = "Vai trò nền tảng", Order = 40)]
    public const string Manage = "Platform.Role.Manage";

    [Display(Description = "Xem vai trò nền tảng", GroupName = "Vai trò nền tảng", Order = 41)]
    public const string View = "Platform.Role.View";

    [Display(Description = "Tạo vai trò nền tảng", GroupName = "Vai trò nền tảng", Order = 42)]
    public const string Create = "Platform.Role.Create";

    [Display(Description = "Sửa vai trò nền tảng", GroupName = "Vai trò nền tảng", Order = 43)]
    public const string Update = "Platform.Role.Update";

    [Display(Description = "Xóa vai trò nền tảng", GroupName = "Vai trò nền tảng", Order = 44)]
    public const string Delete = "Platform.Role.Delete";
}