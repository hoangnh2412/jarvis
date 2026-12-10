namespace Platform.Catalog.Contracts;

/// <summary>
/// Consumer registers callback to check before deactivating/hiding/deleting an item (CAT-BR-029).
/// DI: AddScoped, multiple implementations — CAT calls all.
/// </summary>
public interface ICatalogUsageChecker
{
    /// <summary>Returns true if the consumer is currently using this item.</summary>
    Task<bool> IsInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default);
}
