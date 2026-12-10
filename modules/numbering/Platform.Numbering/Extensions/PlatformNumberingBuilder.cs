using Microsoft.Extensions.Hosting;

namespace Platform.Numbering.Extensions;

/// <summary>Builder fluent sau <c>AddPlatformNumbering</c>.</summary>
public sealed class PlatformNumberingBuilder
{
    internal PlatformNumberingBuilder(IHostApplicationBuilder hostBuilder)
    {
        HostBuilder = hostBuilder;
    }

    public IHostApplicationBuilder HostBuilder { get; }
}
