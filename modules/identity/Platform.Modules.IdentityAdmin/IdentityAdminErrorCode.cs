using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.IdentityAdmin;

/// <summary>Mã lỗi quản trị user nền tảng.</summary>
public class IdentityAdminErrorCode : IErrorCode
{
    [Display(Description = "Không tìm thấy user nền tảng.")]
    public const string PlatformUserNotFound = "98601";

    [Display(Description = "Không xóa được user nền tảng.")]
    public const string PlatformUserDeleteFailed = "98602";

    [Display(Description = "Thiếu tên đăng nhập hoặc mật khẩu.")]
    public const string InstallInputRequired = "98603";

    [Display(Description = "Hệ thống đã được cài đặt.")]
    public const string AlreadyInstalled = "98604";

    [Display(Description = "Mật khẩu không đạt chính sách.")]
    public const string InstallPasswordInvalid = "98605";

    [Display(Description = "Không thấy tenant trên catalog khi tạo tài khoản quản trị.")]
    public const string CatalogTenantNotFound = "98606";

    [Display(Description = "Thông tin tài khoản quản trị ban đầu không hợp lệ (tên đăng nhập ≤ 256, mật khẩu ≤ 128, không rỗng).")]
    public const string CatalogAdminInvalid = "98607";

    [Display(Description = "Thiếu vai trò hệ thống trên Master.")]
    public const string SystemRoleMissing = "98608";
}
