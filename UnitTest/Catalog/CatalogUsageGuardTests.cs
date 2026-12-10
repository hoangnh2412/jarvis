using Platform.Catalog;
using Platform.Catalog.Contracts;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace UnitTest.Catalog;

/// <summary>
/// Unit tests for <see cref="CatalogUsageGuard"/> usage checker aggregation.
/// </summary>
public sealed class CatalogUsageGuardTests
{
    [Fact]
    public async Task NoCheckers_AllowsDelete()
    {
        var guard = new CatalogUsageGuard(Array.Empty<ICatalogUsageChecker>());

        // Should not throw
        await guard.EnsureNotInUseAsync(Guid.NewGuid());
    }

    [Fact]
    public async Task SingleChecker_ReturnsFalse_AllowsDelete()
    {
        var checker = new StubChecker(false);
        var guard = new CatalogUsageGuard(new[] { checker });

        await guard.EnsureNotInUseAsync(Guid.NewGuid());
    }

    [Fact]
    public async Task SingleChecker_ReturnsTrue_ThrowsConflict()
    {
        var checker = new StubChecker(true);
        var guard = new CatalogUsageGuard(new[] { checker });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            guard.EnsureNotInUseAsync(Guid.NewGuid()));

        Assert.Equal(CatalogErrorCode.ItemInUse, ex.Code);
    }

    [Fact]
    public async Task MultipleCheckers_OneReturnsTrue_ThrowsConflict()
    {
        var checkerA = new StubChecker(false);
        var checkerB = new StubChecker(true);
        var checkerC = new StubChecker(false);
        var guard = new CatalogUsageGuard(new ICatalogUsageChecker[] { checkerA, checkerB, checkerC });

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            guard.EnsureNotInUseAsync(Guid.NewGuid()));

        Assert.Equal(CatalogErrorCode.ItemInUse, ex.Code);
    }

    [Fact]
    public async Task MultipleCheckers_AllReturnFalse_AllowsDelete()
    {
        var guard = new CatalogUsageGuard(new ICatalogUsageChecker[]
        {
            new StubChecker(false),
            new StubChecker(false),
            new StubChecker(false),
        });

        await guard.EnsureNotInUseAsync(Guid.NewGuid());
    }

    [Fact]
    public async Task Checker_ReceivesCorrectItemId()
    {
        var targetId = Guid.NewGuid();
        var recorder = new RecordingChecker();
        var guard = new CatalogUsageGuard(new[] { recorder });

        await guard.EnsureNotInUseAsync(targetId);

        Assert.Equal(targetId, recorder.LastCheckedId);
    }

    // ---- Stubs ----

    private sealed class StubChecker : ICatalogUsageChecker
    {
        private readonly bool _inUse;
        public StubChecker(bool inUse) => _inUse = inUse;

        public Task<bool> IsInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default)
            => Task.FromResult(_inUse);
    }

    private sealed class RecordingChecker : ICatalogUsageChecker
    {
        public Guid? LastCheckedId { get; private set; }

        public Task<bool> IsInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default)
        {
            LastCheckedId = catalogItemId;
            return Task.FromResult(false);
        }
    }
}
