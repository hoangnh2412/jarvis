using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Orgs.Abstractions;

/// <summary>
/// Snapshot cột chuẩn cho SPI (<see cref="IOrgCatalog"/>). Cột host: read model riêng + <c>IOrgCatalogReadMapper</c>.
/// </summary>
public sealed class OrgDescriptor
{
    public Guid Id { get; init; }

    public Guid TenantId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary>Mức khoá của riêng org.</summary>
    public CatalogLockLevel LockLevel { get; init; }

    /// <summary>
    /// Mức khoá thật (chỉ đọc) = mức cao nhất trên chuỗi tenant gốc … tenant, org gốc … org (ADR 2026-11-19 D4).
    /// </summary>
    public CatalogLockLevel EffectiveLockLevel { get; init; }

    public Guid? ParentId { get; init; }
}
