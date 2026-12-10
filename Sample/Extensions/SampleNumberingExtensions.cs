using Platform.Numbering.Api.Extensions;
using Platform.Numbering.EntityFramework.Extensions;
using Platform.Numbering.Extensions;
using Sample.Persistence;

namespace Sample.Extensions;

/// <summary>Đăng ký module Numbering cho Sample host.</summary>
public static class SampleNumberingExtensions
{
    public static WebApplicationBuilder AddSampleNumbering(this WebApplicationBuilder builder)
    {
        builder.AddPlatformNumbering()
            .UseEntityFramework<ISampleTenantUnitOfWork>()
            .UseHttpApi();

        return builder;
    }
}
