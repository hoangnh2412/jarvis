using Platform.Catalog.Contracts;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Catalog;

/// <summary>
/// Before hide/deactivate/delete: calls all registered <see cref="ICatalogUsageChecker"/>
/// instances. If any returns true, throws <see cref="ConflictException"/>
/// with <see cref="CatalogErrorCode.ItemInUse"/> (CAT-BR-013, CAT-BR-029).
/// </summary>
public sealed class CatalogUsageGuard
{
    private readonly IEnumerable<ICatalogUsageChecker> _checkers;

    public CatalogUsageGuard(IEnumerable<ICatalogUsageChecker> checkers)
    {
        _checkers = checkers ?? throw new ArgumentNullException(nameof(checkers));
    }

    /// <summary>
    /// Throw if any consumer module reports that <paramref name="catalogItemId"/> is in use.
    /// </summary>
    public async Task EnsureNotInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default)
    {
        foreach (var checker in _checkers)
        {
            var inUse = await checker.IsInUseAsync(catalogItemId, cancellationToken).ConfigureAwait(false);
            if (inUse)
                throw new ConflictException(CatalogErrorCode.ItemInUse);
        }
    }
}
