using Platform.DDD.Domain.Entities;
using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Orgs;

/// <summary>
/// Cột chuẩn catalog Org trên Master DB. Host implement interface này và thêm property riêng.
/// </summary>
public interface IOrgManagementEntity : ITenantEntity, IEntity<Guid>
{
    Guid? ParentId { get; set; }

    string Code { get; set; }

    string Name { get; set; }

    /// <summary>Mức khoá riêng (ADR 2026-11-19 realm-scope-lock D4). Không xoá org — khoá thay cho vô hiệu hoá.</summary>
    CatalogLockLevel LockLevel { get; set; }
}
