using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Platform.Authentication;
using Platform.DDD.Domain.DataStorages;
using Platform.DDD.Domain.Services;

namespace Platform.Multitenancy.DataStorages;

/// <summary>
/// Default <see cref="ITenantIdResolverFactory"/>: keyed <see cref="ITenantIdResolver"/> in order —
/// <see cref="HeaderTenantIdResolver"/> → <see cref="UserTenantIdResolver"/> → <see cref="QueryTenantIdResolver"/> →
/// <see cref="HostTenantIdResolver"/>.
/// Phiên có claim <c>realm</c> (ADR 2026-11-19 realm-scope-lock D2): tenant chỉ lấy từ phạm vi đã kiểm
/// (<see cref="ICurrentTenantAccessor"/>) hoặc claim của phiên App — không đọc header / query / host.
/// Connection opening reads the accessor first in <see cref="TenantConnectionStringResolverFactory"/>.
/// </summary>
public class TenantIdResolverFactory(IServiceProvider serviceProvider) : ITenantIdResolverFactory
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public virtual async Task<Guid?> GetTenantIdAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetRealmPrincipal(out var appSession))
            return await ResolveForRealmAsync(appSession, cancellationToken).ConfigureAwait(false);

        var tenantId = await TryResolveAsync(nameof(HeaderTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        tenantId = await TryResolveAsync(nameof(UserTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        tenantId = await TryResolveAsync(nameof(QueryTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        tenantId = await TryResolveAsync(nameof(HostTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        return null;
    }

    public virtual async Task<Guid?> GetTenantIdForOrgScopeAsync(CancellationToken cancellationToken = default)
    {
        if (TryGetRealmPrincipal(out var appSession))
            return await ResolveForRealmAsync(appSession, cancellationToken).ConfigureAwait(false);

        var tenantId = await TryResolveAsync(nameof(UserTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        tenantId = await TryResolveAsync(nameof(QueryTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        tenantId = await TryResolveAsync(nameof(HostTenantIdResolver), cancellationToken).ConfigureAwait(false);
        if (tenantId.HasValue)
            return tenantId;

        return null;
    }

    /// <summary>Principal đã đăng nhập và mang claim <c>realm</c>; <paramref name="isApp"/> = phiên App.</summary>
    private bool TryGetRealmPrincipal(out bool isApp)
    {
        var principal = _serviceProvider.GetService<IHttpContextAccessor>()?.HttpContext?.User;
        isApp = AccessTokenRealm.IsApp(principal);
        return isApp || AccessTokenRealm.IsPlatform(principal);
    }

    private async Task<Guid?> ResolveForRealmAsync(bool isApp, CancellationToken cancellationToken)
    {
        var ambient = _serviceProvider.GetService<ICurrentTenantAccessor>()?.TenantId;
        if (ambient.HasValue)
            return ambient;

        return isApp
            ? await TryResolveAsync(nameof(UserTenantIdResolver), cancellationToken).ConfigureAwait(false)
            : null;
    }

    private async Task<Guid?> TryResolveAsync(string resolverKey, CancellationToken cancellationToken)
    {
        var resolver = _serviceProvider.GetRequiredKeyedService<ITenantIdResolver>(resolverKey);
        return await resolver.GetTenantIdAsync(cancellationToken).ConfigureAwait(false);
    }
}
