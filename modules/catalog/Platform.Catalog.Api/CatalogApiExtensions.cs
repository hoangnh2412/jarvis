using Microsoft.Extensions.DependencyInjection;
using Platform.Catalog.Api.Controllers;

namespace Platform.Catalog.Api;

/// <summary>
/// DI registration for Catalog HTTP API layer.
/// </summary>
public static class CatalogApiExtensions
{
    /// <summary>
    /// Register <see cref="CatalogController"/> assembly for MVC controller discovery.
    /// </summary>
    public static IServiceCollection AddCatalogApi(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddApplicationPart(typeof(CatalogController).Assembly);

        return services;
    }
}
