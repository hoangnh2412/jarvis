using Sample.Services;

namespace Sample.Extensions;

public static class SampleApplicationServicesExtensions
{
    public static WebApplicationBuilder AddSampleApplicationServices(this WebApplicationBuilder builder)
    {
        builder.AddSampleSettings();
        builder.AddSampleTenants();
        builder.AddSampleOrgs();
        builder.AddSampleBusinessProfile();
        builder.Services.AddScoped<ImportExportSettingReader>();
        builder.Services.AddScoped<IStudentService, StudentService>();
        builder.AddSampleFiles();
        builder.AddSampleCatalog();
        builder.AddSampleNumbering();

        return builder;
    }
}
