using Microsoft.Extensions.DependencyInjection;
using Platform.DDD.Domain.DataStorages;
using Platform.DDD.Domain.Services;
using Platform.Multitenancy;
using Platform.ORM.EntityFramework.DataStorages;

namespace UnitTest.Authorization;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D2.1 (T14): phiên App đổi sang tenant con (TH2) → dữ liệu theo tenant con,
/// nhưng identity (tài khoản, vai trò, quyền) vẫn đọc ở tenant gốc của tài khoản — tenant trong token.
/// Kết nối của DbContext identity phải trỏ tenant gốc dù ambient đã đổi.
/// </summary>
public sealed class HomeTenantIdentityConnectionTests
{
    private static readonly Guid HomeTenant = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private static readonly Guid ChildTenant = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    /// <summary>Context nghiệp vụ — không có resolver riêng.</summary>
    private sealed class BusinessContextProbe;

    /// <summary>Context identity — host đăng ký resolver tenant gốc theo tên context.</summary>
    private sealed class IdentityContextProbe;

    [Fact(DisplayName = "Dữ liệu: context nghiệp vụ đi theo tenant đã đổi (ambient) — TH2 giữ nguyên")]
    public async Task Business_context_follows_switched_tenant()
    {
        var (factory, accessor) = CreateFactory(homeTenant: HomeTenant);

        using var scope = accessor.BeginScope(ChildTenant);
        var connection = await factory.GetConnectionStringAsync(typeof(BusinessContextProbe));

        Assert.Equal($"Database={ChildTenant}", connection);
    }

    [Fact(DisplayName = "Identity: context identity trỏ tenant gốc của tài khoản dù ambient là tenant con (D2.1)")]
    public async Task Identity_context_stays_on_home_tenant_after_switch()
    {
        var (factory, accessor) = CreateFactory(homeTenant: HomeTenant);

        using var scope = accessor.BeginScope(ChildTenant);
        var connection = await factory.GetConnectionStringAsync(typeof(IdentityContextProbe));

        Assert.Equal($"Database={HomeTenant}", connection);
    }

    [Fact(DisplayName = "Identity: không có tenant gốc (worker / Platform) → theo ambient như cũ")]
    public async Task Identity_context_without_home_tenant_falls_back_to_ambient()
    {
        var (factory, accessor) = CreateFactory(homeTenant: null);

        using var scope = accessor.BeginScope(ChildTenant);
        var connection = await factory.GetConnectionStringAsync(typeof(IdentityContextProbe));

        Assert.Equal($"Database={ChildTenant}", connection);
    }

    private static (ITenantConnectionStringResolverFactory Factory, ICurrentTenantAccessor Accessor) CreateFactory(Guid? homeTenant)
    {
        var accessor = new CurrentTenantAccessor();
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentTenantAccessor>(accessor);
        services.AddSingleton<ITenantIdResolverFactory>(new FixedTenantIdResolverFactory(null));
        services.AddKeyedSingleton<ITenantConnectionStringResolver>(nameof(ConfigConnectionStringResolver), new DatabaseNameResolver());
        services.AddKeyedSingleton<ITenantConnectionStringResolver>(nameof(BusinessContextProbe), new DatabaseNameResolver());
        services.AddKeyedSingleton<ITenantConnectionStringResolver>(nameof(IdentityContextProbe), new DatabaseNameResolver());
        // Host khai: context identity lấy tenant từ resolver riêng (tenant gốc trong token), không theo ambient.
        services.AddKeyedSingleton<ITenantIdResolver>(nameof(IdentityContextProbe), new FixedTenantIdResolver(homeTenant));
        services.AddScoped<ITenantConnectionStringResolverFactory, TenantConnectionStringResolverFactory>();

        var provider = services.BuildServiceProvider();
        return (provider.CreateScope().ServiceProvider.GetRequiredService<ITenantConnectionStringResolverFactory>(), accessor);
    }

    private sealed class DatabaseNameResolver : ITenantConnectionStringResolver
    {
        public Task<string?> GetConnectionStringAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>($"Database={name}");
    }

    private sealed class FixedTenantIdResolver(Guid? tenantId) : ITenantIdResolver
    {
        public Task<Guid?> GetTenantIdAsync(CancellationToken cancellationToken = default) => Task.FromResult(tenantId);
    }

    private sealed class FixedTenantIdResolverFactory(Guid? tenantId) : ITenantIdResolverFactory
    {
        public Task<Guid?> GetTenantIdAsync(CancellationToken cancellationToken = default) => Task.FromResult(tenantId);

        public Task<Guid?> GetTenantIdForOrgScopeAsync(CancellationToken cancellationToken = default) => Task.FromResult(tenantId);
    }
}
