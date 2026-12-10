using Microsoft.EntityFrameworkCore;
using Platform.DDD.Domain.Repositories;
using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs;
using Platform.Orgs.Persistence;

namespace Platform.Orgs.EntityFramework.Persistence;

/// <summary>Store catalog qua <see cref="IUnitOfWork"/> và <see cref="IRepository{TEntity}"/>.</summary>
public sealed class OrgStore<TOrg, TUnitOfWork>(TUnitOfWork unitOfWork) : IOrgStore<TOrg>
    where TOrg : class, IOrgManagementEntity
    where TUnitOfWork : class, IUnitOfWork
{
    private readonly TUnitOfWork _unitOfWork = unitOfWork;

    public async Task<TOrg?> FindTrackedAsync(Guid tenantId, Guid id, CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return await repo.GetByIdAsync(x => x.Id == id && x.TenantId == tenantId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<TOrg?> FindByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return await repo.GetByIdAsync(
            x => x.TenantId == tenantId && x.Code == code,
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> CodeExistsAsync(
        Guid tenantId,
        string code,
        Guid? exceptId,
        CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return await repo.GetQuery().AnyAsync(
            x => x.TenantId == tenantId
                && x.Code == code
                && (exceptId == null || x.Id != exceptId),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TOrg>> ListAsync(
        Guid tenantId,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(tenantId, cancellationToken).ConfigureAwait(false);
        var query = repo.GetQuery().Where(x => x.TenantId == tenantId);

        if (lockLevel is CatalogLockLevel level)
            query = query.Where(x => x.LockLevel == level);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }

        return await query.OrderBy(x => x.Code).ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<TOrg?> FindAnyAsync(Guid id, CancellationToken cancellationToken)
    {
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TOrg>>(cancellationToken).ConfigureAwait(false);
        return await repo.GetQuery()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<TOrg>> ListAllAsync(
        Guid? tenantId,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken)
    {
        var repo = await _unitOfWork.GetRepositoryAsync<IRepository<TOrg>>(cancellationToken).ConfigureAwait(false);
        var query = repo.GetQuery().IgnoreQueryFilters();

        if (tenantId is Guid tenant)
            query = query.Where(x => x.TenantId == tenant);

        if (lockLevel is CatalogLockLevel level)
            query = query.Where(x => x.LockLevel == level);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }

        return await query
            .OrderBy(x => x.TenantId)
            .ThenBy(x => x.Code)
            .AsNoTracking()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task AddAsync(TOrg entity, CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(entity.TenantId, cancellationToken).ConfigureAwait(false);
        await repo.InsertAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public async Task RemoveAsync(TOrg entity, CancellationToken cancellationToken)
    {
        var repo = await RepositoryAsync(entity.TenantId, cancellationToken).ConfigureAwait(false);
        await repo.DeleteAsync(entity, cancellationToken).ConfigureAwait(false);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _unitOfWork.SaveChangesAsync(cancellationToken);

    private async Task<IRepository<TOrg>> RepositoryAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await _unitOfWork.SwitchDbContextAsync(tenantId, cancellationToken).ConfigureAwait(false);
        return await _unitOfWork.GetRepositoryAsync<IRepository<TOrg>>(cancellationToken).ConfigureAwait(false);
    }
}
