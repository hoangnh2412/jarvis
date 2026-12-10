using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Tenants.Services;

/// <summary>Profile ambient đọc từ catalog. Không chứa chuỗi kết nối.</summary>
public sealed class TenantCatalogProfile : ICurrentTenantIdentity
{
    public Guid? TenantId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public Guid? ParentId { get; init; }

    /// <summary>Mức khoá riêng của tenant.</summary>
    public CatalogLockLevel LockLevel { get; init; }

    /// <summary>Mức khoá thật (gộp chuỗi tenant cha).</summary>
    public CatalogLockLevel EffectiveLockLevel { get; init; }
}
