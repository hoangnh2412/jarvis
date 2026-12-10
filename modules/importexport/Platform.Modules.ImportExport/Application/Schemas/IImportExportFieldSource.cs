using Platform.Modules.ImportExport.Application.Schemas.Models;

namespace Platform.Modules.ImportExport.Application.Schemas;

/// <summary>
/// Nguồn định nghĩa field ImportExport theo EntityKey.
/// Host product đăng ký provider (DB catalog); không reflection runtime.
/// </summary>
public interface IImportExportFieldSource
{
    IReadOnlyList<ImportExportFieldSchema> GetFields(string entityKey);
}
