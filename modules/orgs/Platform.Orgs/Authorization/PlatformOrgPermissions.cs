using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Orgs.Authorization;

[Display(Name = "Platform", Description = "Org", Order = 20)]
public sealed class PlatformOrgPermissions : IPermissionDefinition
{
    [Display(Description = "Mở menu quản trị org", GroupName = "Org", Order = 20)]
    public const string Manage = "Platform.Org.Manage";

    [Display(Description = "Xem catalog org", GroupName = "Org", Order = 21)]
    public const string View = "Platform.Org.View";

    [Display(Description = "Tạo org", GroupName = "Org", Order = 22)]
    public const string Create = "Platform.Org.Create";

    [Display(Description = "Sửa org", GroupName = "Org", Order = 23)]
    public const string Update = "Platform.Org.Update";

    [Display(Description = "Khoá / mở khoá organization (lan xuống org con)", GroupName = "Org", Order = 24)]
    public const string Delete = "Platform.Org.Delete";
}