using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Orgs.Persistence;

/// <summary>Persistence nội bộ catalog. EF đăng ký implementation; test thay bằng store bộ nhớ.</summary>
public interface IOrgStore<TOrg>
    where TOrg : class, IOrgManagementEntity
{
    Task<TOrg?> FindTrackedAsync(Guid tenantId, Guid id, CancellationToken cancellationToken);

    Task<TOrg?> FindByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken);

    Task<bool> CodeExistsAsync(Guid tenantId, string code, Guid? exceptId, CancellationToken cancellationToken);

    /// <param name="tenantId">Tenant chứa org.</param>
    /// <param name="lockLevel">Lọc theo mức khoá riêng; null là mọi mức.</param>
    /// <param name="search">Lọc theo mã / tên.</param>
    /// <param name="cancellationToken">Huỷ thao tác.</param>
    Task<IReadOnlyList<TOrg>> ListAsync(
        Guid tenantId,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken);

    /// <summary>Tìm org theo Id trên toàn catalog (Org lưu trên Master, Id duy nhất).</summary>
    Task<TOrg?> FindAnyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Danh sách org mọi tenant trong một truy vấn — chỉ cho site Platform.</summary>
    Task<IReadOnlyList<TOrg>> ListAllAsync(
        Guid? tenantId,
        CatalogLockLevel? lockLevel,
        string? search,
        CancellationToken cancellationToken);

    Task AddAsync(TOrg entity, CancellationToken cancellationToken);

    Task RemoveAsync(TOrg entity, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
