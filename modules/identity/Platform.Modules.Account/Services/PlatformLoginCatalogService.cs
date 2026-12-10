using Platform.Modules.Account.Abstractions;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Abstractions;
using Platform.Tenants.Services;

namespace Platform.Modules.Account.Services;

/// <summary>
/// Danh mục tenant/org cho màn đăng nhập app (chỉ Id, Code, Name). Ẩn tenant/org có mức khoá thật là khoá đọc-ghi
/// (ADR 2026-11-19 realm-scope-lock D2/D4); không trả trạng thái khoá.
/// </summary>
public sealed class PlatformLoginCatalogService(
    ITenantManager tenants,
    IOrgCatalog orgs) : IPlatformLoginCatalogService
{
    public async Task<IReadOnlyList<LoginCatalogItem>> ListActiveTenantsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await tenants.ListAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows
            .Where(row => row.EffectiveLockLevel != CatalogLockLevel.ReadWrite)
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .Select(row => new LoginCatalogItem(row.Id, row.Code, row.Name))
            .ToArray();
    }

    public async Task<IReadOnlyList<LoginCatalogItem>> ListActiveOrgsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await tenants.GetByIdAsync(tenantId, cancellationToken).ConfigureAwait(false);
        var hidden = tenant is null || tenant.EffectiveLockLevel == CatalogLockLevel.ReadWrite;
        if (hidden)
            throw new NotFoundException(AccountErrorCode.TenantUnavailable);

        var rows = await orgs.ListAsync(tenantId, cancellationToken: cancellationToken).ConfigureAwait(false);
        return rows
            .Where(row => row.EffectiveLockLevel != CatalogLockLevel.ReadWrite)
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .Select(row => new LoginCatalogItem(row.Id, row.Code, row.Name))
            .ToArray();
    }
}
