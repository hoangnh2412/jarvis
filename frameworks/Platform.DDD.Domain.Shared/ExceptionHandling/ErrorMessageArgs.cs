namespace Platform.DDD.Domain.Shared.ExceptionHandling;

/// <summary>
/// Tham số điền vào chỗ trống <c>{0}</c>, <c>{1}</c>… của <c>Description</c> mã lỗi — câu vẫn lấy từ catalog
/// <see cref="ErrorCodeHelper"/>. Chỉ truyền dữ liệu nghiệp vụ (tên cột, mã template, số dòng…), không truyền chi tiết kỹ thuật hay PII.
/// </summary>
public sealed class ErrorMessageArgs(params object?[] values)
{
    public IReadOnlyList<object?> Values { get; } = values;
}
