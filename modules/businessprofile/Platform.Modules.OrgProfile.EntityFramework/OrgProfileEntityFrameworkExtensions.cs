using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Platform.Modules.BusinessProfile.EntityFramework;

public static class BusinessProfileEntityFrameworkExtensions
{
    /// <summary>Store EF cho hồ sơ; <typeparamref name="TProvider"/> trỏ DbContext có bảng <c>org_profile</c> của host.</summary>
    public static IServiceCollection AddBusinessProfileEntityFramework<TProvider>(this IServiceCollection services)
        where TProvider : class, IBusinessProfileDbContextProvider
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<IBusinessProfileDbContextProvider, TProvider>();
        services.TryAddScoped<IBusinessProfileStore, EfBusinessProfileStore>();
        return services;
    }
}
