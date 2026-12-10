using System.ComponentModel.DataAnnotations;
using Platform.Permissions.Abstractions;

namespace Platform.Modules.IdentityAdmin.Authorization;

[Display(Name = "Platform", Description = "Shell", Order = 0)]
public sealed class PlatformShellPermissions : IPermissionDefinition
{
    [Display(Description = "Vào ứng dụng", Order = 1)]
    public const string Access = "Platform.Shell.Access";
}