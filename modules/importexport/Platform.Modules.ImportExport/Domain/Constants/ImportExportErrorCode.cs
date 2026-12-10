using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.ImportExport.Domain.Constants;

/// <summary>
/// Business error codes for the ImportExport module (989xx). Câu có chỗ trống <c>{n}</c> điền qua <see cref="ErrorMessageArgs"/>;
/// <c>"{0}"</c> = câu chi tiết lấy từ <see cref="EngineMessages"/>.
/// </summary>
public class ImportExportErrorCode : IErrorCode
{
    [Display(Description = "{0}")]
    public const string InvalidTemplate = "98901";

    [Display(Description = "Unsupported file format '{0}'.")]
    public const string UnsupportedFile = "98902";

    [Display(Description = "File size '{0:N0}' bytes exceeds configured limit '{1:N0}' bytes.")]
    public const string FileTooLarge = "98903";

    [Display(Description = "Row count '{0:N0}' exceeds configured limit '{1:N0}'.")]
    public const string RowLimitExceeded = "98904";

    [Display(Description = "{0}")]
    public const string ExcelParsingFailed = "98905";

    [Display(Description = "{0}")]
    public const string ExportFailed = "98906";

    [Display(Description = "{0} exceeded configured timeout of {1} second(s). Increase ExcelEngine:ImportTimeoutSeconds / ExportTimeoutSeconds, or use async jobs (GĐ2) for very large files.")]
    public const string OperationTimeout = "98907";

    [Display(Description = "Template '{0}' was not found.")]
    public const string TemplateNotFound = "98908";

    [Display(Description = "Template '{0}' already exists.")]
    public const string TemplateAlreadyExists = "98909";

    [Display(Description = "Import/export entity '{0}' was not found.")]
    public const string ImportExportEntityNotFound = "98910";

    [Display(Description = "Import/export entity '{0}' has no fields in the EF model.")]
    public const string ImportExportFieldsNotConfigured = "98915";

    [Display(Description = "File is required.")]
    public const string FileRequired = "98911";

    [Display(Description = "TemplateCode is required.")]
    public const string TemplateCodeRequired = "98912";

    [Display(Description = "Template name is required.")]
    public const string TemplateNameRequired = "98913";

    [Display(Description = "Import failed: {0} row(s) have validation errors.")]
    public const string ImportFailedWithRowErrors = "98914";
}
