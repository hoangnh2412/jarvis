namespace Platform.Catalog.Contracts;

/// <summary>
/// Consumer interface — read effective items/groups for the current scope.
/// </summary>
public interface ICatalogReader
{
    /// <summary>List effective items for the current scope.</summary>
    Task<IReadOnlyList<EffectiveCatalogItem>> ListEffectiveItemsAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);

    /// <summary>Get a single effective item by code.</summary>
    Task<EffectiveCatalogItem?> GetEffectiveItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);

    /// <summary>List effective groups for the current scope.</summary>
    Task<IReadOnlyList<EffectiveCatalogGroup>> ListEffectiveGroupsAsync(
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);
}
