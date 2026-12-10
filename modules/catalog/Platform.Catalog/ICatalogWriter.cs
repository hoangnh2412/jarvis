using Platform.Catalog.Contracts;

namespace Platform.Catalog;

/// <summary>
/// Internal writer interface — only CAT API uses this.
/// Handles CRUD, override, revert, hide, and deactivate operations.
/// </summary>
public interface ICatalogWriter
{
    Task<CatalogGroupEntity> CreateGroupAsync(CreateCatalogGroupInput input, CancellationToken cancellationToken = default);

    Task<CatalogGroupEntity> UpdateGroupAsync(UpdateCatalogGroupInput input, CancellationToken cancellationToken = default);

    Task DeleteGroupAsync(string groupCode, Guid? tenantId, Guid? orgId, CancellationToken cancellationToken = default);

    Task<CatalogItemEntity> CreateItemAsync(CreateCatalogItemInput input, CancellationToken cancellationToken = default);

    Task<CatalogItemEntity> UpdateItemAsync(UpdateCatalogItemInput input, CancellationToken cancellationToken = default);

    Task DeleteItemAsync(string groupCode, string itemCode, Guid? tenantId, Guid? orgId, CancellationToken cancellationToken = default);

    /// <summary>Create shadow row (override) at current scope for an item from a broader scope.</summary>
    Task<CatalogItemEntity> OverrideItemAsync(OverrideCatalogItemInput input, CancellationToken cancellationToken = default);

    /// <summary>Soft-delete the override row, reverting to the base scope item.</summary>
    Task RevertOverrideAsync(string groupCode, string itemCode, Guid? tenantId, Guid? orgId, CancellationToken cancellationToken = default);

    /// <summary>Create/update override with isHidden=true (CAT-BR-015: no children allowed).</summary>
    Task HideItemAsync(string groupCode, string itemCode, Guid? tenantId, Guid? orgId, CancellationToken cancellationToken = default);

    /// <summary>Create/update override with isActive=false.</summary>
    Task DeactivateItemAsync(string groupCode, string itemCode, Guid? tenantId, Guid? orgId, CancellationToken cancellationToken = default);
}

// ───────────────────── Input models ─────────────────────

/// <summary>Input for creating a catalog group.</summary>
public sealed class CreateCatalogGroupInput
{
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public Guid? TenantId { get; set; }
    public Guid? OrgId { get; set; }
    public string? ParentGroupCode { get; set; }
    public int SortOrder { get; set; }
    public string? Metadata { get; set; }
}

/// <summary>Input for updating a catalog group (name, sortOrder, metadata only).</summary>
public sealed class UpdateCatalogGroupInput
{
    public string Code { get; set; } = default!;
    public Guid? TenantId { get; set; }
    public Guid? OrgId { get; set; }
    public string Name { get; set; } = default!;
    public int SortOrder { get; set; }
    public string? Metadata { get; set; }
}

/// <summary>Input for creating a catalog item.</summary>
public sealed class CreateCatalogItemInput
{
    public string GroupCode { get; set; } = default!;
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public Guid? TenantId { get; set; }
    public Guid? OrgId { get; set; }
    public Guid? ParentItemId { get; set; }
    public Guid? ParentInGroupItemId { get; set; }
    public int SortOrder { get; set; }
    public string? Metadata { get; set; }
}

/// <summary>Input for updating a catalog item.</summary>
public sealed class UpdateCatalogItemInput
{
    public string GroupCode { get; set; } = default!;
    public string Code { get; set; } = default!;
    public Guid? TenantId { get; set; }
    public Guid? OrgId { get; set; }
    public string Name { get; set; } = default!;
    public Guid? ParentItemId { get; set; }
    public Guid? ParentInGroupItemId { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Metadata { get; set; }
}

/// <summary>Input for overriding (shadow) an item at the current scope.</summary>
public sealed class OverrideCatalogItemInput
{
    public string GroupCode { get; set; } = default!;
    public string Code { get; set; } = default!;
    public Guid? TenantId { get; set; }
    public Guid? OrgId { get; set; }
    public string? Name { get; set; }
    public Guid? ParentItemId { get; set; }
    public Guid? ParentInGroupItemId { get; set; }
    public int? SortOrder { get; set; }
    public bool? IsActive { get; set; }
    public string? Metadata { get; set; }
}
