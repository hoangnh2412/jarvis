namespace Platform.DDD.Domain.Services;

/// <summary>
/// Đọc mức khoá thật của tenant / org cho đăng nhập, làm mới phiên và phạm vi request
/// (ADR 2026-11-19 realm-scope-lock D4). Implementation nằm ở module catalog (Platform.Orgs).
/// </summary>
public interface ICatalogLockReader
{
    /// <param name="tenantId">Tenant cần tra.</param>
    /// <param name="orgId">Org thuộc <paramref name="tenantId"/>; null thì chỉ tra tenant.</param>
    /// <param name="cancellationToken">Huỷ thao tác.</param>
    Task<CatalogLockState> GetAsync(Guid tenantId, Guid? orgId, CancellationToken cancellationToken = default);
}
