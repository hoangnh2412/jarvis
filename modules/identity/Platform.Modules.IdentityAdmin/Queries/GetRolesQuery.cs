namespace Platform.Modules.IdentityAdmin.Queries;

using Platform.DDD.Domain.Shared.Messaging;

public sealed record GetRolesQuery : IQuery;

public sealed record RoleSummaryDto
{
    public required Guid RoleId { get; init; }
    public required string Name { get; init; }
    public string? DisplayName { get; init; }
    public required int RoleLevel { get; init; }
    public required bool IsSystemRole { get; init; }
    public bool IsActive { get; init; } = true;
    public IReadOnlyCollection<string> Permissions { get; init; } = [];
    public IReadOnlyCollection<string> Policies { get; init; } = [];
    /// <summary>F14: tenant scope of the role (BR-032).</summary>
    public Guid? TenantId { get; init; }
    /// <summary>F14: org scope of the role (BR-032).</summary>
    public Guid? OrgId { get; init; }
}
