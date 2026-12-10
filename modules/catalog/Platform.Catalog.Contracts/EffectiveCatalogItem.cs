namespace Platform.Catalog.Contracts;

/// <summary>
/// Effective item after merging 3 scope tiers (System / Tenant / Org).
/// Id is the original item Id (stable); name/sortOrder/metadata from the nearest tier.
/// </summary>
public sealed record EffectiveCatalogItem(
    Guid Id,
    string GroupCode,
    string Code,
    string Name,
    Guid? ParentItemId,
    Guid? ParentInGroupItemId,
    int SortOrder,
    bool IsActive,
    bool IsSystem,
    string? MetadataJson);
