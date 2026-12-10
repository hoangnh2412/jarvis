namespace Platform.Modules.ImportExport.Application.Schemas.Models;

public sealed record ImportExportEntitySummary(string Key, string DisplayName);

public sealed record ImportExportFieldSchema(
    string Name,
    string DisplayName,
    string DataType,
    string ClrType,
    bool Required,
    int? MinLength,
    int? MaxLength,
    decimal? Min,
    decimal? Max,
    string? Regex,
    bool IsNumeric);

/// <summary>
/// Đăng ký EntityKey — <see cref="ClrType"/> trỏ entity trong EF model để GetFields.
/// </summary>
public sealed record RegisteredImportExportEntity(string Key, string DisplayName, Type ClrType);
