using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Orgs.Abstractions;

/// <summary>
/// Đọc và kiểm tra catalog Org cho module khác (IdentityAdmin, OrgStructure).
/// Caller truyền <c>tenantId</c> tường minh — không lấy ambient.
/// </summary>
public interface IOrgCatalog
{
    Task<OrgDescriptor?> GetAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default);

    Task<OrgDescriptor?> GetByCodeAsync(string code, Guid tenantId, CancellationToken cancellationToken = default);

    /// <param name="tenantId">Tenant chứa org.</param>
    /// <param name="lockLevel">Lọc theo mức khoá riêng của org; null là mọi mức.</param>
    /// <param name="search">Lọc theo mã / tên.</param>
    /// <param name="cancellationToken">Huỷ thao tác.</param>
    Task<IReadOnlyList<OrgDescriptor>> ListAsync(
        Guid tenantId,
        CatalogLockLevel? lockLevel = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Org phải tồn tại trong tenant và không khoá đọc-ghi (mức riêng). Không thấy thì NotFound; khoá đọc-ghi thì Conflict.
    /// </summary>
    Task ValidateForAssignmentAsync(Guid orgId, Guid tenantId, CancellationToken cancellationToken = default);
}
