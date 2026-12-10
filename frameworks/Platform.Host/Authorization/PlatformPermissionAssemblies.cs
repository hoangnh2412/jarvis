using System.Reflection;
using Platform.Modules.IdentityAdmin.Authorization;
using Platform.Modules.Setting.Authorization;
using Platform.Orgs.Authorization;
using Platform.Tenants.Authorization;

namespace Platform.Host.Authorization;

/// <summary>Assembly quét <see cref="Platform.Permissions.Abstractions.IPermissionDefinition"/> khi host khởi tạo identity.</summary>
public static class PlatformPermissionAssemblies
{
    public static IReadOnlyList<Assembly> Default { get; } =
    [
        typeof(SystemPermissions).Assembly,
        typeof(PlatformTenantPermissions).Assembly,
        typeof(PlatformOrgPermissions).Assembly,
        typeof(PlatformSettingPermissions).Assembly,
    ];
}