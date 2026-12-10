namespace Platform.Modules.ImportExport.Application.Schemas;

/// <summary>
/// Đánh dấu property không đưa vào catalog GetFields (Excel config tick show/hide).
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class ImportExportIgnoreAttribute : Attribute;
