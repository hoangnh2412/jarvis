using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Catalog;

/// <summary>Mã lỗi module Catalog.</summary>
public class CatalogErrorCode : IErrorCode
{
    [Display(Description = "Không tìm thấy nhóm danh mục")]
    public const string GroupNotFound = "97201";

    [Display(Description = "Không tìm thấy mục danh mục")]
    public const string ItemNotFound = "97202";

    [Display(Description = "Mã nhóm danh mục đã tồn tại")]
    public const string GroupCodeAlreadyExists = "97203";

    [Display(Description = "Mã mục danh mục đã tồn tại trong nhóm")]
    public const string ItemCodeAlreadyExists = "97204";

    [Display(Description = "Không thể xoá nhóm hệ thống")]
    public const string CannotDeleteSystemGroup = "97205";

    [Display(Description = "Không thể xoá mục hệ thống")]
    public const string CannotDeleteSystemItem = "97206";

    [Display(Description = "Không thể xoá nhóm còn chứa mục")]
    public const string GroupHasItems = "97207";

    [Display(Description = "Mục đang được sử dụng bởi module khác")]
    public const string ItemInUse = "97208";

    [Display(Description = "Phát hiện vòng lặp trong cây cha-con")]
    public const string CycleDetected = "97209";

    [Display(Description = "Không thể ẩn mục có con trong cây effective")]
    public const string CannotHideItemWithChildren = "97210";

    [Display(Description = "Dữ liệu danh mục không hợp lệ")]
    public const string InvalidInput = "97211";

    [Display(Description = "Mã danh mục không đổi sau khi tạo")]
    public const string CodeImmutable = "97212";

    [Display(Description = "Nhóm danh mục cha không tồn tại")]
    public const string ParentGroupNotFound = "97213";

    [Display(Description = "Không tìm thấy mục gốc để revert override")]
    public const string NoOverrideToRevert = "97214";
}
