using Asp.Versioning;
using MiniExcelLibs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Platform.Modules.ImportExport.API.Constants;
using Platform.Modules.ImportExport.Application.Common.Validation;
using Platform.Modules.ImportExport.API.Helpers;
using Platform.Modules.ImportExport.API.Mapping;
using Platform.Modules.ImportExport.API.Models;
using Platform.Modules.ImportExport.Application.Schemas;
using Platform.Modules.ImportExport.Application.Schemas.Models;
using Platform.Modules.ImportExport.Domain.Constants;
using Platform.Authentication.Realms;

namespace Platform.Modules.ImportExport.API.Controllers;

/// <summary>
/// HTTP API chuẩn CRUD template Excel.
/// Đăng ký qua <c>AddCoreImport(...).UseHttpApi()</c> — không kèm Authorize (host tự bảo vệ nếu cần).
/// </summary>
[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/templates")]
public sealed class TemplatesController(
    ITemplateService templateService,
    IImportExportFieldSource fieldSource,
    ILogger<TemplatesController> logger) : AppApiControllerBase
{
    [HttpPost]
    [Consumes(ConfigurationKeys.MultipartFormData)]
    [ProducesResponseType<TemplateApiResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TemplateApiResponse>> Create(
        [FromForm] CreateTemplateForm form,
        CancellationToken cancellationToken)
    {
        ImportExportRequestGuard.RequireFile(form.File?.Length);

        using var scope = BeginTemplateScope("Create", form.Code);
        logger.LogInformation(EngineLogMessages.ApiTemplateMutation, "Create", form.Code);

        var layout = ColumnMappingParser.ParseLayout(Request.Form[ImportExportFormFieldNames.Mappings]);
        var created = await templateService.CreateAsync(new CreateTemplateRequest
        {
            Code = form.Code,
            Name = form.Name,
            FileName = form.File.FileName,
            Content = await ReadBytesAsync(form.File, cancellationToken),
            Mappings = layout.Mappings,
            Sheets = layout.Sheets,
            SheetName = layout.SheetName,
            HeaderRow = form.HeaderRow,
            StartRow = form.StartRow,
            RowCount = form.RowCount
        }, cancellationToken);

        return Ok(TemplateApiMapper.ToApi(created));
    }

    [HttpPatch("{code}")]
    [Consumes("application/json")]
    [ProducesResponseType<TemplateApiResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TemplateApiResponse>> UpdateMetadata(
        string code,
        [FromBody] UpdateTemplateMetadataForm form,
        CancellationToken cancellationToken)
    {
        ImportExportRequestGuard.RequireTemplateName(form.Name);

        using var scope = BeginTemplateScope("UpdateMetadata", code);
        logger.LogInformation(EngineLogMessages.ApiTemplateMutation, "UpdateMetadata", code);

        var updated = await templateService.UpdateMetadataAsync(code, new UpdateTemplateMetadataRequest
        {
            Name = form.Name
        }, cancellationToken);

        return Ok(TemplateApiMapper.ToApi(updated));
    }

    [HttpPut("{code}/configuration")]
    [Consumes(ConfigurationKeys.MultipartFormData)]
    [ProducesResponseType<TemplateApiResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TemplateApiResponse>> UpdateConfiguration(
        string code,
        [FromForm] UpdateTemplateConfigurationForm form,
        CancellationToken cancellationToken)
    {
        using var scope = BeginTemplateScope("UpdateConfiguration", code);
        logger.LogInformation(EngineLogMessages.ApiTemplateMutation, "UpdateConfiguration", code);
        return Ok(TemplateApiMapper.ToApi(await UpdateConfigurationCoreAsync(code, form, cancellationToken)));
    }

    /// <summary>Deprecated — use PUT <c>{code}/configuration</c>.</summary>
    [HttpPut("{code}")]
    [Consumes(ConfigurationKeys.MultipartFormData)]
    [ProducesResponseType<TemplateApiResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TemplateApiResponse>> Update(
        string code,
        [FromForm] UpdateTemplateConfigurationForm form,
        CancellationToken cancellationToken)
    {
        using var scope = BeginTemplateScope("Update", code);
        logger.LogInformation(EngineLogMessages.ApiTemplateMutation, "Update", code);
        return Ok(TemplateApiMapper.ToApi(await UpdateConfigurationCoreAsync(code, form, cancellationToken)));
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<TemplateApiResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TemplateApiResponse>>> List(
        CancellationToken cancellationToken)
    {
        var items = await templateService.ListAsync(cancellationToken);
        IReadOnlyList<TemplateApiResponse> response = items
            .Select(TemplateApiMapper.ToApi)
            .ToList();
        return Ok(response);
    }

    [HttpGet("{code}")]
    [ProducesResponseType<TemplateApiResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TemplateApiResponse>> Get(
        string code,
        CancellationToken cancellationToken)
    {
        var template = await templateService.GetAsync(code, cancellationToken);
        return Ok(TemplateApiMapper.ToApi(template));
    }

    [HttpGet("{code}/downloadFile")]
    [ProducesResponseType<FileDownloadResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FileDownloadResponse>> DownloadFile(
        string code,
        CancellationToken cancellationToken)
    {
        var template = await templateService.GetAsync(code, cancellationToken);
        return Ok(new FileDownloadResponse
        {
            FileName = template.FileName,
            ContentType = ExportResult.ContentType,
            ContentBase64 = Convert.ToBase64String(template.Content)
        });
    }

    /// <summary>
    /// Đọc tiêu đề cột từ file Excel + map với field schema của entity → trả mappings hoàn chỉnh.
    /// FE chỉ hiển thị, không tự match.
    /// </summary>
    [HttpPost("parse-headers")]
    [Consumes(ConfigurationKeys.MultipartFormData)]
    public async Task<ActionResult<ParseHeadersMappingResult>> ParseHeaders(
        [FromForm] ParseHeadersForm form,
        CancellationToken cancellationToken)
    {
        ImportExportRequestGuard.RequireFile(form.File?.Length);

        var headerRow = form.HeaderRow < 1 ? 1 : form.HeaderRow;
        var sheetName = form.SheetName?.Trim();

        // 1. Đọc Excel headers bằng MiniExcel
        await using var stream = form.File.OpenReadStream();

        // Copy stream vào MemoryStream (MiniExcel cần seekable stream)
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        var sheetNames = MiniExcel.GetSheetNames(memoryStream);
        if (sheetNames.Count == 0)
            return Ok(new ParseHeadersMappingResult { SheetName = null, Mappings = [] });

        var resolvedSheet = string.IsNullOrWhiteSpace(sheetName)
            ? sheetNames[0]
            : sheetNames.FirstOrDefault(s =>
                  string.Equals(s.Trim(), sheetName, StringComparison.OrdinalIgnoreCase))
              ?? sheetNames[0];

        memoryStream.Position = 0;
        var rows = await MiniExcel.QueryAsync(memoryStream, useHeaderRow: false, sheetName: resolvedSheet);
        var headers = new List<string>();
        var rowIndex = 0;
        foreach (var row in rows)
        {
            rowIndex++;
            if (rowIndex != headerRow) continue;
            if (row is IDictionary<string, object> cells)
            {
                foreach (var cell in cells.Values)
                {
                    var value = cell?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(value))
                        headers.Add(value);
                }
            }
            break;
        }

        // 2. Lấy field schemas nếu có entityKey
        var entityKey = form.EntityKey?.Trim();
        var fields = !string.IsNullOrWhiteSpace(entityKey)
            ? fieldSource.GetFields(entityKey)
            : [];

        // 3. Build lookup: name + displayName → field (cho auto-match)
        var byName = new Dictionary<string, ImportExportFieldSchema>(StringComparer.OrdinalIgnoreCase);
        var byDisplay = new Dictionary<string, ImportExportFieldSchema>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            byName.TryAdd(field.Name.Trim(), field);
            if (!string.Equals(field.Name, field.DisplayName, StringComparison.OrdinalIgnoreCase))
                byDisplay.TryAdd(field.DisplayName.Trim(), field);
        }

        // 4. Map mỗi Excel header → field (by name, displayName, bỏ (*)); null nếu không match
        var usedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mappings = new List<ParseHeadersMapping>();

        foreach (var header in headers)
        {
            var cleanHeader = header.Replace("(*)", "").Replace("*", "").Trim();
            ImportExportFieldSchema? matched = null;

            // Try exact/clean match on field name
            if (byName.TryGetValue(header, out var f1) && usedFields.Add(f1.Name))
                matched = f1;
            else if (byName.TryGetValue(cleanHeader, out var f2) && usedFields.Add(f2.Name))
                matched = f2;
            // Try match on displayName
            else if (byDisplay.TryGetValue(header, out var f3) && usedFields.Add(f3.Name))
                matched = f3;
            else if (byDisplay.TryGetValue(cleanHeader, out var f4) && usedFields.Add(f4.Name))
                matched = f4;

            mappings.Add(new ParseHeadersMapping
            {
                ColumnName = header,
                FieldName = matched?.Name,
                Required = matched?.Required ?? false,
                Unique = false,
                Regex = matched?.Regex,
                MinLength = matched?.MinLength,
                MaxLength = matched?.MaxLength,
                Min = matched is { IsNumeric: true } ? matched.Min : null,
                Max = matched is { IsNumeric: true } ? matched.Max : null,
            });
        }

        // 5. Thêm field chưa match (không có trong Excel) — user có thể map thêm
        foreach (var field in fields)
        {
            if (usedFields.Contains(field.Name)) continue;
            mappings.Add(new ParseHeadersMapping
            {
                ColumnName = null,
                FieldName = field.Name,
                Required = field.Required,
                Unique = false,
                Regex = field.Regex,
                MinLength = field.MinLength,
                MaxLength = field.MaxLength,
                Min = field is { IsNumeric: true } ? field.Min : null,
                Max = field is { IsNumeric: true } ? field.Max : null,
            });
        }

        return Ok(new ParseHeadersMappingResult { SheetName = resolvedSheet, Mappings = mappings });
    }

    [HttpDelete("{code}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Delete(
        string code,
        CancellationToken cancellationToken)
    {
        using var scope = BeginTemplateScope("Delete", code);
        logger.LogInformation(EngineLogMessages.ApiTemplateMutation, "Delete", code);
        await templateService.DeleteAsync(code, cancellationToken);
        return Ok();
    }

    private IDisposable? BeginTemplateScope(string operation, string? code) =>
        logger.BeginScope(new Dictionary<string, object?>
        {
            [LogPropertyNames.Operation] = operation,
            [LogPropertyNames.TemplateCode] = code?.Trim(),
            [LogPropertyNames.FileName] = null,
            [LogPropertyNames.Phase] = "Template"
        });

    private async Task<TemplateDetail> UpdateConfigurationCoreAsync(
        string code,
        UpdateTemplateConfigurationForm form,
        CancellationToken cancellationToken)
    {
        byte[]? content = null;
        string? fileName = null;
        if (form.File is not null)
        {
            ImportExportRequestGuard.RequireFile(form.File.Length);

            content = await ReadBytesAsync(form.File, cancellationToken);
            fileName = form.File.FileName;
        }

        IReadOnlyList<ColumnMapping>? mappings = null;
        IReadOnlyList<SheetTemplate>? sheets = null;
        string? sheetName = null;
        if (Request.Form.ContainsKey(ImportExportFormFieldNames.Mappings) &&
            Request.Form[ImportExportFormFieldNames.Mappings].Any(v => !string.IsNullOrWhiteSpace(v)))
        {
            var layout = ColumnMappingParser.ParseLayout(Request.Form[ImportExportFormFieldNames.Mappings]);
            mappings = layout.Mappings;
            sheets = layout.Sheets;
            sheetName = layout.SheetName;
        }

        return await templateService.UpdateConfigurationAsync(code, new UpdateTemplateConfigurationRequest
        {
            FileName = fileName,
            Content = content,
            Mappings = mappings,
            Sheets = sheets,
            SheetName = sheetName,
            HeaderRow = form.HeaderRow,
            StartRow = form.StartRow,
            RowCount = form.RowCount
        }, cancellationToken);
    }

    private static async Task<byte[]> ReadBytesAsync(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        using var memory = new MemoryStream(capacity: (int)Math.Min(file.Length, int.MaxValue));
        await stream.CopyToAsync(memory, cancellationToken);
        return memory.ToArray();
    }
}
