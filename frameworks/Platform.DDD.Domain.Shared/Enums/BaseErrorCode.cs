using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.DDD.Domain.Shared.Enums;

/// <summary>
/// The class defining the default error codes
/// </summary>
public class BaseErrorCode : IErrorCode
{
    [Display(Description = "OK")]
    public const string OK = "00000";

    [Display(Description = "Something went wrong")]
    public const string Error = "99999";

    // 99{status}: mã framework bọc HTTP status — dùng khi lỗi không có mã nghiệp vụ riêng.

    [Display(Description = "Yêu cầu không hợp lệ.")]
    public const string BadRequest = "99400";

    [Display(Description = "Chưa đăng nhập hoặc phiên đã hết hạn.")]
    public const string Unauthorized = "99401";

    [Display(Description = "Không có quyền thực hiện thao tác này.")]
    public const string Forbidden = "99403";

    [Display(Description = "Không tìm thấy dữ liệu.")]
    public const string NotFound = "99404";

    [Display(Description = "Dữ liệu bị xung đột.")]
    public const string Conflict = "99409";

    [Display(Description = "Dữ liệu không hợp lệ để xử lý.")]
    public const string UnprocessableEntity = "99422";

    [Display(Description = "Lỗi hệ thống.")]
    public const string InternalServerError = "99500";

    [Display(Description = "Reached request limit.")]
    public const string RateLimited = "99001";

    [Display(Description = "Captcha is required")]
    public const string CaptchaIsRequired = "99002";

    [Display(Description = "The data you edited has been changed by another user. Please refresh and try again.")]
    public const string ConcurrentUpdateOccurred = "99003";
}
