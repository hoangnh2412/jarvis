using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.Account.Services;

/// <summary>
/// Khoá tenant / org khi đăng nhập hoặc làm mới phiên App (ADR 2026-11-19 realm-scope-lock D4).
/// Khoá đọc-ghi ⇒ 403 <see cref="AccountErrorCode.TenantLocked"/> / <see cref="AccountErrorCode.OrgLocked"/>;
/// khoá ghi ⇒ phiên chỉ đọc (claim <c>access_mode=readonly</c>).
/// </summary>
internal static class AppSessionLock
{
    /// <returns><c>true</c> khi phiên phải ở chế độ chỉ đọc.</returns>
    public static async Task<bool> RequireUsableAsync(
        ICatalogLockReader locks,
        Guid tenantId,
        Guid orgId,
        CancellationToken cancellationToken)
    {
        var state = await locks.GetAsync(tenantId, orgId, cancellationToken).ConfigureAwait(false);
        if (state.Tenant == CatalogLockLevel.ReadWrite)
            throw new ForbiddenException(AccountErrorCode.TenantLocked);

        if (state.Org == CatalogLockLevel.ReadWrite)
            throw new ForbiddenException(AccountErrorCode.OrgLocked);

        return state.Effective == CatalogLockLevel.Write;
    }
}
