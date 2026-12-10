using Platform.DDD.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Platform.DDD.Domain.DataStorages;

/// <summary>
/// Default <see cref="ITenantConnectionStringResolverFactory"/>: tenant id from
/// <see cref="ICurrentTenantAccessor"/> then <see cref="ITenantIdResolverFactory"/>, connection string from keyed
/// <see cref="ITenantConnectionStringResolver"/> (key = <c>DbContext</c> type name):
/// no tenant → <c>ConnectionStrings:{DbContextName}</c>; with tenant → connection name = tenant <see cref="Guid"/>.
/// </summary>
/// <remarks>
/// Host có thể đăng ký keyed <see cref="ITenantIdResolver"/> theo tên <c>DbContext</c>: context đó lấy tenant từ
/// resolver riêng trước ambient (ADR 2026-11-19 realm-scope-lock D2.1 — context identity trỏ tenant gốc của tài khoản
/// dù phiên đã đổi sang tenant con). Resolver riêng trả <c>null</c> thì về chuỗi mặc định: ambient (job / provisioner
/// <c>BeginScope</c>) rồi <see cref="ITenantIdResolverFactory"/>. Danh tính máy (API key, Basic — không có claim realm)
/// vì thế vẫn theo header / query như trước; D2.1 chỉ ghim theo claim của phiên đăng nhập.
/// </remarks>
public sealed class TenantConnectionStringResolverFactory(
    ICurrentTenantAccessor currentTenantAccessor,
    ITenantIdResolverFactory tenantIdResolverFactory,
    IServiceProvider serviceProvider)
    : ITenantConnectionStringResolverFactory
{
    private readonly ICurrentTenantAccessor _currentTenantAccessor = currentTenantAccessor;
    private readonly ITenantIdResolverFactory _tenantIdResolverFactory = tenantIdResolverFactory;
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public async Task<string?> GetConnectionStringAsync(Type dbContextType, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContextType);

        var contextResolver = _serviceProvider.GetKeyedService<ITenantIdResolver>(dbContextType.Name);
        Guid? tenantId = contextResolver is null
            ? null
            : await contextResolver.GetTenantIdAsync(cancellationToken).ConfigureAwait(false);
        tenantId ??= _currentTenantAccessor.TenantId;
        if (!tenantId.HasValue)
            tenantId = await _tenantIdResolverFactory.GetTenantIdAsync(cancellationToken).ConfigureAwait(false);

        if (tenantId is null)
        {
            var configResolver = _serviceProvider.GetRequiredKeyedService<ITenantConnectionStringResolver>(nameof(ConfigConnectionStringResolver));
            return await configResolver.GetConnectionStringAsync(dbContextType.Name, cancellationToken).ConfigureAwait(false);
        }

        var tenantResolver = _serviceProvider.GetRequiredKeyedService<ITenantConnectionStringResolver>(dbContextType.Name);
        var connectionString = await tenantResolver
            .GetConnectionStringAsync(tenantId.Value.ToString(), cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"No connection string resolved for tenant '{tenantId}' and DbContext '{dbContextType.Name}'. " +
                "Register the tenant in the master database or use AddCoreDbContext<TDb, TConnectionStringResolver> for dedicated databases.");
        }

        return connectionString;
    }
}
