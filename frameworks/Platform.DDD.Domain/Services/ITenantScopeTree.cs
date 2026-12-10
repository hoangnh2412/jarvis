namespace Platform.DDD.Domain.Services;

/// <summary>Cây tenant cho phạm vi request: tenant đích có nằm trong cây (chính nó hoặc con, mọi cấp) của tenant gốc không.</summary>
public interface ITenantScopeTree
{
    Task<bool> IsSameOrDescendantAsync(Guid rootTenantId, Guid tenantId, CancellationToken cancellationToken = default);
}
