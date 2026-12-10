using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>
/// Quyền chuyển ngữ cảnh giữa tenant con và org của tenant con (IAM-BR-005, IAM-BR-006).
/// <list type="bullet">
/// <item><see cref="SwitchChild"/>: chuyển sang tenant con bất kỳ trong cây.</item>
/// <item><see cref="AccessChildOrg"/>: truy cập org của tenant con (kèm <see cref="SwitchChild"/>).</item>
/// </list>
/// Org cùng tenant đăng nhập luôn được truy cập, không cần quyền.
/// </summary>
[Display(Name = "System", Description = "Chuyển ngữ cảnh", Order = 60)]
public sealed class ContextSwitchPermissions : IPermissionDefinition
{
    [Display(Description = "Chuyển sang tenant con", GroupName = "Chuyển ngữ cảnh", Order = 60)]
    public const string SwitchChild = "Tenant.SwitchChild";

    [Display(Description = "Truy cập org trong tenant con", GroupName = "Chuyển ngữ cảnh", Order = 61)]
    public const string AccessChildOrg = "Tenant.AccessChildOrg";
}
