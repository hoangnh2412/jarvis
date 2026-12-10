using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Tenants;

/// <summary>
/// Bản ghi catalog tenant trên Master DB. Kế thừa <see cref="ITenantManagementEntity"/>.
/// </summary>
public interface ITenantCatalogEntity : ITenantManagementEntity
{
    string Code { get; set; }

    string Name { get; set; }

    /// <summary>Mức khoá riêng (ADR 2026-11-19 realm-scope-lock D4). Không xoá tenant — khoá thay cho vô hiệu hoá.</summary>
    CatalogLockLevel LockLevel { get; set; }
}
