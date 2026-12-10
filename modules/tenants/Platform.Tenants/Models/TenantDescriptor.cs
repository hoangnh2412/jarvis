using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Tenants.Models;

/// <summary>Cột chuẩn trả về cho API vận hành. Danh sách không kèm chuỗi kết nối.</summary>
public sealed class TenantDescriptor
{
    public Guid Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary>Mức khoá của riêng tenant.</summary>
    public CatalogLockLevel LockLevel { get; init; }

    /// <summary>Mức khoá thật = mức cao nhất trên chuỗi tenant gốc … tenant (chỉ đọc).</summary>
    public CatalogLockLevel EffectiveLockLevel { get; init; }

    public Guid? ParentId { get; init; }

    /// <summary>Chỉ có trên đọc một bản ghi và sau khi ghi. Danh sách để null.</summary>
    public string? ConnectionString { get; init; }
}
