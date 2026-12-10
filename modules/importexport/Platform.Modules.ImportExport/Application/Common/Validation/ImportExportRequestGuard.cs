using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.ImportExport.Application.Import.Models;
using Platform.Modules.ImportExport.Domain.Constants;

namespace Platform.Modules.ImportExport.Application.Common.Validation;

/// <summary>
/// Kiểm đầu vào HTTP import/export và kết quả import — ném lỗi có mã để controller không tự xử lý lỗi.
/// </summary>
public static class ImportExportRequestGuard
{
    /// <summary>File thiếu hoặc rỗng ⇒ <see cref="BadRequestException"/> <see cref="ImportExportErrorCode.FileRequired"/>.</summary>
    public static void RequireFile(long? fileLength)
    {
        if (fileLength is null or 0)
            throw new BadRequestException(ImportExportErrorCode.FileRequired);
    }

    /// <summary>Mã template trống ⇒ <see cref="BadRequestException"/> <see cref="ImportExportErrorCode.TemplateCodeRequired"/>.</summary>
    public static string RequireTemplateCode(string? templateCode) =>
        string.IsNullOrWhiteSpace(templateCode)
            ? throw new BadRequestException(ImportExportErrorCode.TemplateCodeRequired)
            : templateCode.Trim();

    /// <summary>Tên template trống ⇒ <see cref="BadRequestException"/> <see cref="ImportExportErrorCode.TemplateNameRequired"/>.</summary>
    public static void RequireTemplateName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BadRequestException(ImportExportErrorCode.TemplateNameRequired);
    }

    /// <summary>
    /// Mọi dòng đều lỗi ⇒ <see cref="BusinessException"/> 422 <see cref="ImportExportErrorCode.ImportFailedWithRowErrors"/>,
    /// <paramref name="content"/> (kết quả từng dòng) đi ở <c>data</c> của envelope lỗi.
    /// </summary>
    public static void ThrowIfAllRowsFailed(ImportResult result, object content)
    {
        var allRowsFailed = result.FailedRowCount > 0 && result.ValidRowCount == 0;
        if (allRowsFailed)
        {
            throw new BusinessException(
                ImportExportErrorCode.ImportFailedWithRowErrors,
                new ErrorMessageArgs(result.FailedRowCount))
            {
                Content = content,
            };
        }
    }
}
