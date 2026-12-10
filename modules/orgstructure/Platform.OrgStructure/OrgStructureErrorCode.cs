using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.OrgStructure;

/// <summary>Mã lỗi cây đơn vị trong một Org.</summary>
public class OrgStructureErrorCode : IErrorCode
{
    [Display(Description = "Không tìm thấy đơn vị hoặc danh mục liên quan")]
    public const string NotFound = "98501";

    [Display(Description = "Mã đã tồn tại trong Org")]
    public const string CodeAlreadyExists = "98502";

    [Display(Description = "Dữ liệu đơn vị không hợp lệ")]
    public const string InvalidInput = "98503";

    [Display(Description = "Đơn vị cha không hợp lệ hoặc tạo vòng")]
    public const string InvalidParent = "98504";

    [Display(Description = "Đơn vị cha đã vô hiệu hóa")]
    public const string ParentInactive = "98505";

    [Display(Description = "Pháp nhân không thuộc Org hoặc đã vô hiệu hóa")]
    public const string InvalidLegalEntity = "98507";

    [Display(Description = "Org đã có đơn vị, không áp mẫu lên cây sẵn có")]
    public const string TemplateNotEmpty = "98509";

    [Display(Description = "Mã loại đơn vị đã tồn tại trong tổ chức.")]
    public const string UnitTypeCodeAlreadyExists = "98510";

    [Display(Description = "Không tìm thấy loại đơn vị.")]
    public const string UnitTypeNotFound = "98511";

    [Display(Description = "Không đổi mã khi đã có đơn vị dùng loại này.")]
    public const string UnitTypeCodeLocked = "98512";

    [Display(Description = "Không xóa loại đơn vị đang được gắn trên cây.")]
    public const string UnitTypeInUse = "98513";

    [Display(Description = "Mã loại đơn vị không hợp lệ.")]
    public const string UnitTypeCodeInvalid = "98514";

    [Display(Description = "Không tìm thấy pháp nhân.")]
    public const string LegalEntityNotFound = "98515";

    [Display(Description = "Không tìm thấy người dùng.")]
    public const string UserNotFound = "98516";

    [Display(Description = "Người dùng đã có trong đơn vị này.")]
    public const string MemberAlreadyExists = "98517";

    [Display(Description = "Không tìm thấy thành viên.")]
    public const string MemberNotFound = "98518";

    [Display(Description = "Không tìm thấy đơn vị.")]
    public const string UnitNotFound = "98519";

    [Display(Description = "Vị trí công việc hoặc cấp chuyên môn không hợp lệ.")]
    public const string MemberJobInvalid = "98520";

    [Display(Description = "Chức vụ không hợp lệ.")]
    public const string MemberJobTitleInvalid = "98521";

    [Display(Description = "Thiếu tenant làm việc cho cơ cấu tổ chức.")]
    public const string WorkingTenantMissing = "98522";

    [Display(Description = "Thiếu tenant hoặc tổ chức đang làm việc.")]
    public const string WorkingScopeMissing = "98523";

    [Display(Description = "Thiếu user, vị trí công việc hoặc cấp chuyên môn.")]
    public const string MemberInputRequired = "98524";

    [Display(Description = "Thiếu vị trí công việc hoặc cấp chuyên môn.")]
    public const string MemberJobRequired = "98525";
}
