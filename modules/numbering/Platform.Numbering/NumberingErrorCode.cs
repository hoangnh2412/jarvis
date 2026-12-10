using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Numbering;

/// <summary>Mã lỗi module NUM — họ 975xx.</summary>
public sealed class NumberingErrorCode : IErrorCode
{
    public string Code { get; }
    public string Description { get; }

    private NumberingErrorCode(string code, string description)
    {
        Code = code;
        Description = description;
    }

    public static readonly NumberingErrorCode TemplateNotFound = new("97501", "Mẫu số không tồn tại");
    public static readonly NumberingErrorCode TemplateDuplicate = new("97502", "Khoá đã tồn tại trong tổ chức");
    public static readonly NumberingErrorCode TemplateInactive = new("97503", "Mẫu số đã vô hiệu hoá");
    public static readonly NumberingErrorCode FormatMissingSEQ = new("97504", "Format phải chứa placeholder {SEQ}");
    public static readonly NumberingErrorCode PlaceholderMissing = new("97505", "Thiếu giá trị cho placeholder");
    public static readonly NumberingErrorCode GuardFailed = new("97506", "Điều kiện hook không thoả");
    public static readonly NumberingErrorCode CounterTooLow = new("97507", "Giá trị counter nhỏ hơn vị trí hiện tại");
    public static readonly NumberingErrorCode SequenceNotFound = new("97508", "Chuỗi không tồn tại");
    public static readonly NumberingErrorCode HistoryNotFound = new("97509", "Bản ghi lịch sử không tồn tại");
    public static readonly NumberingErrorCode HistoryAlreadyDeleted = new("97510", "Bản ghi đã xoá mềm");
    public static readonly NumberingErrorCode StepInvalid = new("97511", "Bước nhảy phải lớn hơn 0");
}
