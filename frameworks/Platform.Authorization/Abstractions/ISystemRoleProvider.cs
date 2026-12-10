namespace Platform.Authorization.Abstractions;

/// <summary>
/// Level hành vi của system role cao nhất mà người dùng đang giữ.
/// Priority: Admin (1000) > TenantAdmin (900) > OrgAdmin (800).
/// </summary>
public enum SystemRoleKind
{
    /// <summary>Không có system role — dùng RBAC/ABAC thông thường.</summary>
    None = 0,

    /// <summary>OrgAdmin (RoleLevel >= 800): RBAC tự động pass, ABAC = SameOrg.</summary>
    OrgAdmin = 800,

    /// <summary>TenantAdmin (RoleLevel >= 900): RBAC tự động pass, ABAC = SameTenant.</summary>
    TenantAdmin = 900,

    /// <summary>Admin (RoleLevel >= 1000): RBAC tự động pass, ABAC bypass hoàn toàn.</summary>
    Admin = 1000,
}

/// <summary>
/// Xác định system role cao nhất của người dùng.
/// System roles (IsSystemRole=true) có hành vi phân quyền đặc biệt theo DEC-ARC-007:
/// <list type="bullet">
///   <item>Admin: RBAC auto pass ALL, ABAC bypass (global).</item>
///   <item>TenantAdmin: RBAC auto pass ALL, ABAC = SameTenant (cố định).</item>
///   <item>OrgAdmin: RBAC auto pass ALL, ABAC = SameOrg (cố định).</item>
/// </list>
/// </summary>
public interface ISystemRoleProvider
{
    /// <summary>
    /// Trả về <see cref="SystemRoleKind"/> cao nhất mà <paramref name="userId"/> đang giữ.
    /// Truy vấn AspNetUserRoles → AspNetRoles nơi IsSystemRole = true, lấy max RoleLevel.
    /// </summary>
    Task<SystemRoleKind> GetSystemRoleAsync(Guid userId, CancellationToken cancellationToken = default);
}