namespace Platform.OrgStructure.Persistence;

public interface IOrgStructureStore<TUnit, TLegalEntity>
    where TUnit : class, IOrganizationalUnitEntity
    where TLegalEntity : class, ILegalEntityEntity
{
    Task<TUnit?> FindUnitAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TUnit>> ListUnitsAsync(Guid orgId, CancellationToken cancellationToken);

    Task AddUnitAsync(TUnit entity, CancellationToken cancellationToken);

    Task<TLegalEntity?> FindLegalEntityAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TLegalEntity>> ListLegalEntitiesAsync(Guid orgId, CancellationToken cancellationToken);

    Task AddLegalEntityAsync(TLegalEntity entity, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
