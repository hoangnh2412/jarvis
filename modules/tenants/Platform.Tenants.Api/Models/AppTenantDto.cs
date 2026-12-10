using Platform.DDD.Domain.Shared.Enums;
using Platform.Tenants.Models;

namespace Platform.Tenants.Api.Models;

/// <summary>Tenant trả cho site App — không có connection string (ADR 2026-11-19 realm-scope-lock D3).</summary>
public sealed record AppTenantDto(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentId,
    CatalogLockLevel LockLevel,
    CatalogLockLevel EffectiveLockLevel)
{
    public static AppTenantDto From(TenantDescriptor tenant) =>
        new(tenant.Id, tenant.Code, tenant.Name, tenant.ParentId, tenant.LockLevel, tenant.EffectiveLockLevel);
}
