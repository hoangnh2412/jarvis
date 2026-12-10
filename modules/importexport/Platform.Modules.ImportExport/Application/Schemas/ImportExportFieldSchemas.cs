using Platform.Modules.ImportExport.Application.Schemas.Models;

namespace Platform.Modules.ImportExport.Application.Schemas;

/// <summary>Factory dựng <see cref="ImportExportFieldSchema"/> cho seed / catalog in-memory.</summary>
public static class ImportExportFieldSchemas
{
    public static ImportExportFieldSchema String(
        string name,
        string? displayName = null,
        bool required = false,
        int? minLength = null,
        int? maxLength = null,
        string? regex = null) =>
        new(
            name,
            displayName ?? name,
            "string",
            typeof(string).FullName!,
            required,
            minLength,
            maxLength,
            null,
            null,
            regex,
            false);

    public static ImportExportFieldSchema Int(
        string name,
        string? displayName = null,
        bool required = false,
        decimal? min = null,
        decimal? max = null) =>
        new(
            name,
            displayName ?? name,
            "int",
            typeof(int).FullName!,
            required,
            null,
            null,
            min,
            max,
            null,
            true);

    public static ImportExportFieldSchema Long(
        string name,
        string? displayName = null,
        bool required = false,
        decimal? min = null,
        decimal? max = null) =>
        new(
            name,
            displayName ?? name,
            "long",
            typeof(long).FullName!,
            required,
            null,
            null,
            min,
            max,
            null,
            true);

    public static ImportExportFieldSchema Decimal(
        string name,
        string? displayName = null,
        bool required = false,
        decimal? min = null,
        decimal? max = null) =>
        new(
            name,
            displayName ?? name,
            "decimal",
            typeof(decimal).FullName!,
            required,
            null,
            null,
            min,
            max,
            null,
            true);

    public static ImportExportFieldSchema Boolean(
        string name,
        string? displayName = null,
        bool required = false) =>
        new(
            name,
            displayName ?? name,
            "boolean",
            typeof(bool).FullName!,
            required,
            null,
            null,
            null,
            null,
            null,
            false);

    public static ImportExportFieldSchema DateTime(
        string name,
        string? displayName = null,
        bool required = false) =>
        new(
            name,
            displayName ?? name,
            "datetime",
            typeof(DateTime).FullName!,
            required,
            null,
            null,
            null,
            null,
            null,
            false);

    public static ImportExportFieldSchema Guid(
        string name,
        string? displayName = null,
        bool required = false) =>
        new(
            name,
            displayName ?? name,
            "guid",
            typeof(Guid).FullName!,
            required,
            null,
            null,
            null,
            null,
            null,
            false);
}
