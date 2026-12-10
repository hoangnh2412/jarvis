using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Models;

namespace Platform.Orgs.Services;

/// <summary>
/// Facade ghi catalog Org trong tenant đang làm việc (<c>ICurrentTenant</c>).
/// Cột host: dùng <see cref="IOrgCatalogReader{TReadModel}"/> + <see cref="Mapping.IOrgCatalogReadMapper{TOrg,TReadModel}"/> (xem <c>UseReadModel</c>).
/// <see cref="OrgDescriptor"/> giữ cho SPI / phản hồi CRUD tối thiểu.
/// </summary>
public interface IOrgManager
{
    /// <summary>CRUD theo ambient tenant (App).</summary>
    Task<OrgDescriptor> CreateAsync(CreateOrgInput input, CancellationToken cancellationToken = default);

    /// <summary>CRUD catalog trên Master (Platform) — tenant explicit, không dùng ambient.</summary>
    Task<OrgDescriptor> CreateInTenantAsync(Guid tenantId, CreateOrgInput input, CancellationToken cancellationToken = default);

    Task<OrgDescriptor> UpdateAsync(Guid id, UpdateOrgInput input, CancellationToken cancellationToken = default);

    Task<OrgDescriptor> UpdateInTenantAsync(Guid tenantId, Guid id, UpdateOrgInput input, CancellationToken cancellationToken = default);

    /// <summary>Đặt mức khoá riêng theo ambient tenant (ADR 2026-11-19 realm-scope-lock D4). Org con nhận khoá qua mức thật.</summary>
    Task<OrgDescriptor> SetLockAsync(Guid id, CatalogLockLevel level, CancellationToken cancellationToken = default);

    /// <summary>Đặt mức khoá riêng với tenant tường minh (Platform).</summary>
    Task<OrgDescriptor> SetLockInTenantAsync(
        Guid tenantId,
        Guid id,
        CatalogLockLevel level,
        CancellationToken cancellationToken = default);

    Task<OrgDescriptor?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrgDescriptor?> GetByIdInTenantAsync(Guid tenantId, Guid id, CancellationToken cancellationToken = default);

    Task<OrgDescriptor?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<OrgDescriptor?> GetByCodeInTenantAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    /// <summary>Danh sách org visible theo ambient tenant (App).</summary>
    Task<IReadOnlyList<OrgDescriptor>> ListAsync(ListOrgsQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Org mọi tenant trong một truy vấn (Platform); lọc tuỳ chọn theo <paramref name="tenantId"/>.</summary>
    Task<IReadOnlyList<OrgDescriptor>> ListCatalogAsync(
        ListOrgsQuery? query = null,
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Org theo Id trên toàn catalog (Platform) — Id duy nhất, không cần tenant.</summary>
    Task<OrgDescriptor?> GetCatalogByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
