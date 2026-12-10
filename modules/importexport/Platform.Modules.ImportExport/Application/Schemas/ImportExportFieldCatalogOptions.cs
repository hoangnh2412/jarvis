using Platform.Modules.ImportExport.Application.Schemas.Models;

namespace Platform.Modules.ImportExport.Application.Schemas;

/// <summary>
/// Catalog field in-memory (Sample / unit test). Product ErpCore GetFields từ EF model Acc/Hrm.
/// </summary>
public sealed class ImportExportFieldCatalogOptions
{
    internal Dictionary<string, List<ImportExportFieldSchema>> Fields { get; } =
        new(StringComparer.OrdinalIgnoreCase);

    public ImportExportFieldCatalogOptions AddFields(
        string entityKey,
        params ImportExportFieldSchema[] fields)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entityKey);
        ArgumentNullException.ThrowIfNull(fields);

        var key = entityKey.Trim();
        if (!Fields.TryGetValue(key, out var list))
        {
            list = [];
            Fields[key] = list;
        }

        foreach (var field in fields)
        {
            ArgumentNullException.ThrowIfNull(field);
            if (list.Any(f => f.Name.Equals(field.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException(
                    $"Duplicate import-export field '{field.Name}' for entity '{key}'.");
            list.Add(field);
        }

        return this;
    }
}
