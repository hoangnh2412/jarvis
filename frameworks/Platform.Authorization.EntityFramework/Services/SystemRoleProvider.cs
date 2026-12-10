namespace Platform.Authorization.EntityFramework.Services;

using Microsoft.EntityFrameworkCore;
using Platform.Authorization.Abstractions;
using Platform.Authorization.EntityFramework.Persistence;

/// <summary>
/// Truy vấn system role cao nhất của user từ AspNetUserRoles → AspNetRoles (IsSystemRole = true).
/// </summary>
public sealed class SystemRoleProvider : ISystemRoleProvider
{
    private readonly IdentityDbContextBase _context;

    public SystemRoleProvider(IdentityDbContextBase context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<SystemRoleKind> GetSystemRoleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var levels = await _context.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(
                _context.Roles.Where(r => r.IsSystemRole),
                ur => ur.RoleId,
                r => r.Id,
                (ur, r) => r.RoleLevel)
            .ToListAsync(cancellationToken);

        if (levels.Count == 0)
            return SystemRoleKind.None;

        var maxLevel = levels.Max();

        return maxLevel switch
        {
            >= 1000 => SystemRoleKind.Admin,
            >= 900 => SystemRoleKind.TenantAdmin,
            >= 800 => SystemRoleKind.OrgAdmin,
            _ => SystemRoleKind.None,
        };
    }
}