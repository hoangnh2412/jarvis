namespace Platform.Catalog.Api;

/// <summary>Request body to create a catalog group.</summary>
public sealed class CreateGroupRequest
{
    public string Code { get; set; } = default!;

    public string Name { get; set; } = default!;

    public string? ParentGroupCode { get; set; }

    public int SortOrder { get; set; }

    public string? Metadata { get; set; }
}

/// <summary>Request body to update a catalog group (name, sortOrder, metadata).</summary>
public sealed class UpdateGroupRequest
{
    public string Name { get; set; } = default!;

    public int SortOrder { get; set; }

    public string? Metadata { get; set; }
}

/// <summary>Request body to create a catalog item within a group.</summary>
public sealed class CreateItemRequest
{
    public string Code { get; set; } = default!;

    public string Name { get; set; } = default!;

    public Guid? ParentItemId { get; set; }

    public Guid? ParentInGroupItemId { get; set; }

    public int SortOrder { get; set; }

    public string? Metadata { get; set; }
}

/// <summary>Request body to update a catalog item.</summary>
public sealed class UpdateItemRequest
{
    public string Name { get; set; } = default!;

    public Guid? ParentItemId { get; set; }

    public Guid? ParentInGroupItemId { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public string? Metadata { get; set; }
}

/// <summary>Request body to override (shadow) an item at the current scope.</summary>
public sealed class OverrideItemRequest
{
    public string? Name { get; set; }

    public Guid? ParentInGroupItemId { get; set; }

    public int? SortOrder { get; set; }

    public bool? IsActive { get; set; }

    public bool? IsHidden { get; set; }

    public string? Metadata { get; set; }
}
