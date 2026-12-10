using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Tenants.Models;

public sealed class CreateTenantInput
{
    public string? Code { get; set; }

    public string? Name { get; set; }

    public string? ConnectionString { get; set; }

    public Guid? ParentId { get; set; }

    public CatalogAdminAccountInput? InitialAdmin { get; set; }
}

public sealed class UpdateTenantInput
{
    public string? Code { get; set; }

    public string? Name { get; set; }

    public string? ConnectionString { get; set; }
}

public sealed class ListTenantsQuery
{
    /// <summary>Lọc theo mức khoá riêng của tenant.</summary>
    public CatalogLockLevel? LockLevel { get; set; }

    public string? Search { get; set; }
}
