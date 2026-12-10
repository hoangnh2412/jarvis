using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Tenants;

/// <summary>Mã lỗi catalog tenant.</summary>
public class TenantErrorCode : IErrorCode
{
    [Display(Description = "Không tìm thấy tenant")]
    public const string NotFound = "98401";

    [Display(Description = "Mã tenant đã tồn tại")]
    public const string CodeAlreadyExists = "98402";

    [Display(Description = "Dữ liệu tenant không hợp lệ")]
    public const string InvalidInput = "98403";

    [Display(Description = "Tenant cha không hợp lệ hoặc tạo vòng")]
    public const string InvalidParent = "98404";

    [Display(Description = "Tenant cha đang bị khóa")]
    public const string ParentInactive = "98405";

    [Display(Description = "Tenant đang bị khóa")]
    public const string Inactive = "98406";

    [Display(Description = "Connection đã được gán — không cho phép ghi lại")]
    public const string ConnectionAlreadySet = "98407";

    [Display(Description = "InitialAdmin is required.")]
    public const string InitialAdminRequired = "98408";

    [Display(Description = "Mã tenant không đổi được sau khi tạo")]
    public const string CodeImmutable = "98409";

    [Display(Description = "Tenant nằm ngoài nhánh của người thao tác")]
    public const string OutsideBranch = "98410";
}
