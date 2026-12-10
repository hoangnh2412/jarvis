using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

[Display(Name = "Platform", Description = "Phạm vi truy cập", Order = 50)]
public sealed class PlatformPolicyScopePermissions : IPermissionDefinition
{
    [Display(Description = "Mở menu phạm vi truy cập", GroupName = "Phạm vi truy cập", Order = 50)]
    public const string Manage = "Platform.PolicyScope.Manage";

    [Display(Description = "Xem phạm vi truy cập", GroupName = "Phạm vi truy cập", Order = 51)]
    public const string View = "Platform.PolicyScope.View";

    [Display(Description = "Tạo phạm vi truy cập", GroupName = "Phạm vi truy cập", Order = 52)]
    public const string Create = "Platform.PolicyScope.Create";

    [Display(Description = "Sửa phạm vi truy cập", GroupName = "Phạm vi truy cập", Order = 53)]
    public const string Update = "Platform.PolicyScope.Update";

    [Display(Description = "Xóa phạm vi truy cập", GroupName = "Phạm vi truy cập", Order = 54)]
    public const string Delete = "Platform.PolicyScope.Delete";
}