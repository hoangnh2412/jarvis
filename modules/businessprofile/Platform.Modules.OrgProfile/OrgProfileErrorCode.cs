using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.BusinessProfile;

/// <summary>Mã lỗi hồ sơ doanh nghiệp — khối <c>987xx</c>.</summary>
public class BusinessProfileErrorCode : IErrorCode
{
    [Display(Description = "Chưa đăng ký org profile extension.")]
    public const string ExtensionNotRegistered = "98701";

    [Display(Description = "Thiếu tenant đang làm việc.")]
    public const string WorkingTenantMissing = "98702";

    [Display(Description = "Thiếu organization đang làm việc.")]
    public const string WorkingOrgMissing = "98703";

    [Display(Description = "Trường {0} vượt {1} ký tự.")]
    public const string FieldTooLong = "98704";

    [Display(Description = "Mã số thuế bắt buộc.")]
    public const string TaxCodeRequired = "98705";

    [Display(Description = "Mã số thuế đã tồn tại trong tổ chức.")]
    public const string TaxCodeDuplicate = "98706";
}
