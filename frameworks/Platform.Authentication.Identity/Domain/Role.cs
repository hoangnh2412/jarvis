namespace Platform.Authentication.Identity.Domain;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// Application role extending ASP.NET Identity role with authorization-specific fields.
/// </summary>
public sealed class Role : IdentityRole<Guid>
{
    public int RoleLevel { get; set; } = 100;
    public bool IsSystemRole { get; set; }
    public string? DisplayName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>F14: Tenant scope of the role (BR-032). null = platform-level role.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>F14: Org scope of the role (BR-032). null = all orgs within tenant.</summary>
    public Guid? OrgId { get; set; }
}
