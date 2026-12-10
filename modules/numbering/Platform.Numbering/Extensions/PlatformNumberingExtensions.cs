using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Platform.Numbering.Abstractions;
using Platform.Numbering.Services;

namespace Platform.Numbering.Extensions;

/// <summary>Đăng ký module Numbering. Store EF đăng ký bằng <c>UseEntityFramework</c>.</summary>
public static class PlatformNumberingExtensions
{
    public static PlatformNumberingBuilder AddPlatformNumbering(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.TryAddScoped<INumberingService, NumberingEngine>();

        return new PlatformNumberingBuilder(builder);
    }
}
