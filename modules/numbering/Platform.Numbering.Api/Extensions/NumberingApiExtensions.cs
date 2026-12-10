using Microsoft.Extensions.DependencyInjection;
using Platform.Numbering.Extensions;

namespace Platform.Numbering.Api.Extensions;

/// <summary>Expose HTTP API cho Numbering (opt-in).</summary>
public static class NumberingApiExtensions
{
    public static PlatformNumberingBuilder UseHttpApi(this PlatformNumberingBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.HostBuilder.Services
            .AddControllers()
            .AddApplicationPart(typeof(NumberingApiExtensions).Assembly);

        return builder;
    }
}
