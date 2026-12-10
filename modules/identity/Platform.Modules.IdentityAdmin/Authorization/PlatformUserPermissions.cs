using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

[Display(Name = "Platform", Description = "Người dùng nền tảng", Order = 30)]
public sealed class PlatformUserPermissions : IPermissionDefinition
{
    [Display(Description = "Mở menu người dùng nền tảng", GroupName = "Người dùng nền tảng", Order = 30)]
    public const string Manage = "Platform.User.Manage";

    [Display(Description = "Xem người dùng nền tảng", GroupName = "Người dùng nền tảng", Order = 31)]
    public const string View = "Platform.User.View";

    [Display(Description = "Tạo người dùng nền tảng", GroupName = "Người dùng nền tảng", Order = 32)]
    public const string Create = "Platform.User.Create";

    [Display(Description = "Sửa người dùng nền tảng", GroupName = "Người dùng nền tảng", Order = 33)]
    public const string Update = "Platform.User.Update";

    [Display(Description = "Xóa người dùng nền tảng", GroupName = "Người dùng nền tảng", Order = 34)]
    public const string Delete = "Platform.User.Delete";
}