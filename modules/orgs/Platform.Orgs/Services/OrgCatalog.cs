using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Persistence;
using Platform.Tenants.Services;

namespace Platform.Orgs.Services;

/// <summary>Đọc catalog theo tenant caller truyền vào. Descriptor kèm mức khoá thật (ADR 2026-11-19 D4).</summary>
public sealed class OrgCatalog<TOrg> : IOrgCatalog
    where TOrg : class, IOrgManagementEntity
{
    private readonly IOrgStore<TOrg> _store;
    private readonly OrgLockEvaluator<TOrg> _locks;

    public OrgCatalog(IOrgStore<TOrg> store, ITenantManager tenants)
    {
        _store = store;
        _locks = new OrgLockEvaluator<TOrg>(store, tenants);
    }

    public async Task<OrgDescriptor?> GetAsync(
        Guid orgId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _store.FindTrackedAsync(tenantId, orgId, cancellationToken).ConfigureAwait(false);
        return entity is null ? null : await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public async Task<OrgDescriptor?> GetByCodeAsync(
        string code,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var entity = await _store.FindByCodeAsync(tenantId, OrgCatalogLimits.NormalizeCode(code), cancellationToken)
            .ConfigureAwait(false);
        return entity is null ? null : await _locks.DescribeAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public Task<IReadOnlyList<OrgDescriptor>> ListAsync(
        Guid tenantId,
        CatalogLockLevel? lockLevel = null,
        string? search = null,
        CancellationToken cancellationToken = default) =>
        _locks.ListAsync([tenantId], lockLevel, search, cancellationToken);

    public async Task ValidateForAssignmentAsync(
        Guid orgId,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var entity = await _store.FindTrackedAsync(tenantId, orgId, cancellationToken).ConfigureAwait(false);
        if (entity is null)
            throw new NotFoundException(OrgErrorCode.NotFound);

        if (entity.LockLevel == CatalogLockLevel.ReadWrite)
            throw new ConflictException(OrgErrorCode.Inactive);
    }
}
