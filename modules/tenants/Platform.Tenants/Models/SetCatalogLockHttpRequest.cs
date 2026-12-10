using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Tenants.Models;

/// <summary>
/// Body <c>PATCH /platform/tenants/{id}/lock</c> và <c>PATCH /platform/orgs/{id}/lock</c> (ADR 2026-11-19 realm-scope-lock D4):
/// <c>{ "level": "none" | "write" | "readWrite" }</c>. Thiếu hoặc sai mức ⇒ 400 (99400).
/// Dùng chung cho hai API để Swagger chỉ có một schema.
/// </summary>
public sealed class SetCatalogLockHttpRequest
{
    public CatalogLockLevel? Level { get; set; }
}
