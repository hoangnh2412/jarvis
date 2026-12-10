using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Tenants.Authorization;

[Display(Name = "Platform", Description = "Tenant", Order = 10)]
public sealed class PlatformTenantPermissions : IPermissionDefinition
{
    [Display(Description = "Mở menu quản trị tenant", GroupName = "Tenant", Order = 10)]
    public const string Manage = "Platform.Tenant.Manage";

    [Display(Description = "Xem catalog tenant", GroupName = "Tenant", Order = 11)]
    public const string View = "Platform.Tenant.View";

    [Display(Description = "Tạo tenant", GroupName = "Tenant", Order = 12)]
    public const string Create = "Platform.Tenant.Create";

    [Display(Description = "Sửa tenant", GroupName = "Tenant", Order = 13)]
    public const string Update = "Platform.Tenant.Update";

    [Display(Description = "Khoá / mở khoá tenant (lan xuống tenant con và org)", GroupName = "Tenant", Order = 14)]
    public const string Delete = "Platform.Tenant.Delete";

    [Display(Description = "Ghi connection tenant (một lần)", GroupName = "Tenant", Order = 15)]
    public const string Connection = "Platform.Tenant.Connection";
}