using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Orgs;

/// <summary>Mã lỗi catalog Org.</summary>
public class OrgErrorCode : IErrorCode
{
    [Display(Description = "Hệ thống chưa xác định được tenant đang thao tác")]
    public const string TenantRequired = "98301";

    [Display(Description = "Không tìm thấy organization trong tenant")]
    public const string NotFound = "98302";

    [Display(Description = "Mã organization đã tồn tại trong tenant")]
    public const string CodeAlreadyExists = "98303";

    [Display(Description = "Organization đang bị khóa")]
    public const string Inactive = "98304";

    [Display(Description = "Dữ liệu organization không hợp lệ")]
    public const string InvalidInput = "98305";

    [Display(Description = "Catalog không xóa cứng organization")]
    public const string HardDeleteDisabled = "98306";

    [Display(Description = "Organization cha không hợp lệ")]
    public const string InvalidParent = "98307";

    [Display(Description = "InitialAdmin is required.")]
    public const string InitialAdminRequired = "98308";

    [Display(Description = "Mã organization không đổi sau khi tạo")]
    public const string CodeImmutable = "98309";
}
