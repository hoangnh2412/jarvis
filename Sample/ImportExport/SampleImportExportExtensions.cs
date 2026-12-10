using Platform.ImportExport.MiniExcel.Extensions;
using Platform.Modules.ImportExport.API.Extensions;
using Platform.Modules.ImportExport.Application.Schemas;
using Platform.Modules.ImportExport.DependencyInjection;
using Platform.Modules.ImportExport.EntityFramework.Extensions;
using Platform.Multitenancy;
using Sample.Entities;
using Sample.ImportExport.Constants;
using Sample.ImportExport.Models;
using Sample.ImportExport.Services;
using Sample.Persistence;

namespace Sample.ImportExport;

public static class SampleImportExportExtensions
{
    public static WebApplicationBuilder AddSampleImportExport(this WebApplicationBuilder builder)
    {
        builder.Services
            .AddImportModulePersister<StudentImportModulePersister>(nameof(StudentImportModulePersister))
            .AddImportModulePersister<UserImportModulePersister>(nameof(UserImportModulePersister));

        // Sample: registry ClrType + catalog in-memory (không Acc/Hrm DbContext).
        builder.AddCoreImport()
            .ConfigureEntities(options =>
            {
                options.Add<StudentImportRow>(ImportExportEntityKeys.Student, "Student");
            })
            .ConfigureFieldCatalog(options =>
            {
                options.AddFields(
                    ImportExportEntityKeys.Student,
                    ImportExportFieldSchemas.String("Name", required: true, maxLength: 200),
                    ImportExportFieldSchemas.Int("Age", min: 1, max: 150));
            })
            .UseMiniExcel()
            .UseEntityFramework<SampleExcelTemplate, ISampleTenantUnitOfWork, CurrentTenantInfo>()
            .UseHttpApi();

        builder.AddCoreExport();

        return builder;
    }
}
