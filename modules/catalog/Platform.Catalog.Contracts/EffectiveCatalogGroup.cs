namespace Platform.Catalog.Contracts;

/// <summary>
/// Effective group after merging 3 scope tiers.
/// </summary>
public sealed record EffectiveCatalogGroup(
    Guid Id,
    string Code,
    string Name,
    string? ParentGroupCode,
    int SortOrder,
    bool IsSystem,
    string? MetadataJson);
