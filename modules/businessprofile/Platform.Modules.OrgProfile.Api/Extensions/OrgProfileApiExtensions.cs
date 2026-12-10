using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Modules.BusinessProfile.Api.Controllers;

namespace Platform.Modules.BusinessProfile.Api.Extensions;

public static class BusinessProfileApiExtensions
{
    /// <summary>API hồ sơ Org (<c>/app/org-profile</c>) + service lõi. Host đăng ký <see cref="IBusinessProfileStore"/>.</summary>
    public static IServiceCollection AddBusinessProfileApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services
            .AddControllers()
            .AddApplicationPart(typeof(BusinessProfileController).Assembly);
        services.TryAddScoped<IBusinessProfileWorkingOwner, BusinessProfileWorkingOwner>();
        services.TryAddScoped<IBusinessProfileService, BusinessProfileService>();

        return services;
    }
}
