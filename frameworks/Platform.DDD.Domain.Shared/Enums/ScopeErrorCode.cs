using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.DDD.Domain.Shared.Enums;

/// <summary>
/// Mã lỗi vùng đăng nhập (realm) và phạm vi tenant/org của request — khối <c>970xx</c>.
/// Mọi lỗi sai phạm vi dùng chung <see cref="OutOfScope"/> để không lộ tenant/org nào tồn tại.
/// </summary>
public class ScopeErrorCode : IErrorCode
{
    [Display(Description = "Phiên đăng nhập không dùng được cho chức năng này.")]
    public const string RealmMismatch = "97001";

    [Display(Description = "Không có quyền làm việc trên tenant hoặc organization này.")]
    public const string OutOfScope = "97002";

    [Display(Description = "Đổi tenant phải chọn kèm organization.")]
    public const string OrgRequired = "97003";

    [Display(Description = "Tài khoản đang ở chế độ chỉ đọc.")]
    public const string ReadOnly = "97004";

    [Display(Description = "Tenant hoặc organization đang bị khóa.")]
    public const string TargetLocked = "97005";

    [Display(Description = "Phiên đăng nhập thiếu thông tin tenant hoặc organization. Đăng nhập lại.")]
    public const string SessionScopeMissing = "97006";
}
