namespace Platform.Modules.IdentityAdmin.Commands;

using Platform.DDD.Domain.Shared.Messaging;

public sealed record CreateRoleCommand : ICommand
{
    public required string Name { get; init; }
    public string? DisplayName { get; init; }
    public required int RoleLevel { get; init; }
    public bool IsActive { get; init; } = true;
    /// <summary>F14: Tenant scope for the role (BR-032). null = inherit from actor.</summary>
    public Guid? TenantId { get; init; }
    /// <summary>F14: Org scope for the role (BR-032). null = inherit from actor.</summary>
    public Guid? OrgId { get; init; }
}

public sealed record CreateRoleResponse
{
    public required Guid RoleId { get; init; }
    public required string Name { get; init; }
}
