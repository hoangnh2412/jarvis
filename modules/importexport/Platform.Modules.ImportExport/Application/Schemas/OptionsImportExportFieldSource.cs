using Microsoft.Extensions.Options;
using Platform.Modules.ImportExport.Application.Schemas.Models;

namespace Platform.Modules.ImportExport.Application.Schemas;

public sealed class OptionsImportExportFieldSource(IOptions<ImportExportFieldCatalogOptions> options)
    : IImportExportFieldSource
{
    public IReadOnlyList<ImportExportFieldSchema> GetFields(string entityKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityKey);
        return options.Value.Fields.TryGetValue(entityKey.Trim(), out var fields)
            ? fields
            : [];
    }
}
