using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Abstractions;
using Platform.Tenants.Services;

namespace Sample.Authentication;

public sealed record LoginScopeOption(Guid Id, string Code, string Name);

/// <summary>
/// Danh mục tenant/org cho màn đăng nhập. Path nằm dưới <c>/api/v{version}/authentication</c> nên không cần working org.
/// Ẩn tenant/org có mức khoá thật là khoá đọc-ghi (ADR 2026-11-19 realm-scope-lock D4); chỉ trả Id, Code, Name.
/// </summary>
public sealed class SampleLoginCatalogService(
    ITenantManager tenants,
    IOrgCatalog orgs)
{
    public async Task<IReadOnlyList<LoginScopeOption>> ListTenantsAsync(CancellationToken cancellationToken)
    {
        var rows = await tenants.ListAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        return rows
            .Where(row => row.EffectiveLockLevel != CatalogLockLevel.ReadWrite)
            .OrderBy(row => row.Id)
            .Select(row => new LoginScopeOption(row.Id, row.Code, string.IsNullOrWhiteSpace(row.Name) ? row.Code : row.Name))
            .ToArray();
    }

    public async Task<IReadOnlyList<LoginScopeOption>> ListOrgsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(tenantId, cancellationToken).ConfigureAwait(false);
        var hidden = tenant is null || tenant.EffectiveLockLevel == CatalogLockLevel.ReadWrite;
        if (hidden)
            return [];

        var rows = await orgs.ListAsync(tenantId, cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows
            .Where(row => row.EffectiveLockLevel != CatalogLockLevel.ReadWrite)
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .Select(row => new LoginScopeOption(row.Id, row.Code, row.Name))
            .ToArray();
    }
}
