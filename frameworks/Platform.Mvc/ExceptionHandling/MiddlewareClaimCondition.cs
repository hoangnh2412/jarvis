namespace Platform.Mvc.ExceptionHandling;

/// <summary>
/// Một điều kiện claim trên <see cref="System.Security.Claims.ClaimsPrincipal"/> (user đã authenticate).
/// </summary>
public sealed class MiddlewareClaimCondition
{
    /// <summary>Loại claim, ví dụ <c>realm</c>.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Giá trị bắt buộc (so khớp không phân biệt hoa thường).
    /// Để trống hoặc null = chỉ cần claim tồn tại.
    /// </summary>
    public string? Value { get; set; }
}
