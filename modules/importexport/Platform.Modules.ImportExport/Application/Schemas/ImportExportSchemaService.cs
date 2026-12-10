using Microsoft.Extensions.Logging;
using Platform.Modules.ImportExport.Application.Schemas.Models;
using Platform.Modules.ImportExport.Domain.Constants;
using Platform.Modules.ImportExport.Domain.Exceptions;

namespace Platform.Modules.ImportExport.Application.Schemas;

public sealed class ImportExportSchemaService(
    IImportExportEntityRegistry registry,
    IImportExportFieldSource fieldSource,
    ILogger<ImportExportSchemaService> logger)
    : IImportExportSchemaService
{
    public IReadOnlyList<ImportExportEntitySummary> ListEntities()
    {
        logger.LogDebug(EngineLogMessages.SchemaListRequested);
        return registry.List();
    }

    public IReadOnlyList<ImportExportFieldSchema> GetFields(string key)
    {
        logger.LogDebug(EngineLogMessages.SchemaFieldsRequested, key);
        if (!registry.TryGet(key, out _))
            throw new ImportExportEntityNotFoundException(key);

        var fields = fieldSource.GetFields(key);
        if (fields.Count == 0)
            throw new ImportExportFieldsNotConfiguredException(key);

        return fields;
    }
}
