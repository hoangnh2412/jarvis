namespace Platform.Mvc.ExceptionHandling;

public class MiddlewareOption
{
    /// <summary>
    /// The configuration allow the use middleware
    /// </summary>
    public bool IsEnable { get; set; } = false;

    /// <summary>
    /// Middleware applies only when request path matches Includes.
    /// If empty, all paths are considered included.
    /// </summary>
    public string[] Includes { get; set; } = [];

    /// <summary>
    /// Middleware is skipped when request path matches Excludes.
    /// </summary>
    public string[] Excludes { get; set; } = [];

    /// <summary>
    /// Bỏ qua middleware khi user đã đăng nhập và <b>tất cả</b> điều kiện claim khớp (AND).
    /// Đọc từ <see cref="Microsoft.AspNetCore.Http.HttpContext.User"/> — cần <c>UseAuthentication</c> trước pipeline này.
    /// </summary>
    public MiddlewareClaimCondition[] SkipWhenClaimsAll { get; set; } = [];
}