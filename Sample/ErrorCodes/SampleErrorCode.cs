using System.ComponentModel.DataAnnotations;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Sample.ErrorCodes;

/// <summary>
/// Mã lỗi nghiệp vụ của sản phẩm demo Sample — khối <c>1xxxx</c> (định dạng số để tương thích <see cref="BusinessException"/> / <c>HResult</c>).
/// Xuất hiện trong catalog <see cref="Platform.DDD.Domain.Shared.ExceptionHandling.ErrorCodeHelper"/> sau khi assembly được load.
/// </summary>
public class SampleErrorCode : IErrorCode
{
    [Display(Description = "Demo: yêu cầu xác thực captcha trước khi thực hiện thao tác.")]
    public const string DemoCaptchaRequired = "10001";

    [Display(Description = "Demo: bản ghi đã bị thay đổi bởi request khác (stale write / concurrent update).")]
    public const string DemoStaleWrite = "10002";

    /// <summary>Mã khi nhánh logic A ném lỗi (ví dụ bước kiểm tra thứ nhất).</summary>
    [Display(Description = "Demo nhánh A: lỗi nghiệp vụ tại bước 001 trong luồng xử lý.")]
    public const string DemoLogicStep001 = "10003";

    /// <summary>Mã khi nhánh logic B ném lỗi (ví dụ bước kiểm tra thứ hai).</summary>
    [Display(Description = "Demo nhánh B: lỗi nghiệp vụ tại bước 002 trong luồng xử lý.")]
    public const string DemoLogicStep002 = "10004";

    [Display(Description = "Bearer token endpoint requires Authentication:Schemes:Bearer:Profiles:*:Source=Storage.")]
    public const string BearerLoginDisabled = "10005";

    [Display(Description = "Password is required.")]
    public const string PasswordRequired = "10006";

    [Display(Description = "Không có user demo '{0}'.")]
    public const string DemoUserNotFound = "10007";

    [Display(Description = "Tenant hoặc Department không hợp lệ.")]
    public const string DemoScopeInvalid = "10008";

    [Display(Description = "Filtering by '{0}' is not allowed on this custom endpoint.")]
    public const string FilterFieldNotAllowed = "10009";

    [Display(Description = "workingTenantId is required (non-empty Guid).")]
    public const string WorkingTenantIdRequired = "10010";

    [Display(Description = "ConnectionString is required.")]
    public const string ConnectionStringRequired = "10011";

    [Display(Description = "Thiếu quyền {0}.")]
    public const string PermissionMissing = "10012";

    [Display(Description = "Department '{0}' không tồn tại.")]
    public const string DepartmentNotFound = "10013";

    /// <summary>Câu là lý do từ chối của policy engine (<c>decision.Reason</c>).</summary>
    [Display(Description = "{0}")]
    public const string PolicyDenied = "10014";

    [Display(Description = "Header {0} phải là một user demo: {1}.")]
    public const string DemoUserHeaderInvalid = "10015";

    [Display(Description = "Send header X-Tenant-Id with the tenant Guid registered in Master.Tenant.")]
    public const string TenantHeaderRequired = "10016";

    [Display(Description = "Không tìm thấy bước với ID: {0}")]
    public const string OnboardingStepNotFound = "10017";

    [Display(Description = "Chưa được cấu hình workflow mapping cho quy trình Onboarding.")]
    public const string OnboardingWorkflowNotConfigured = "10018";

    [Display(Description = "Tenant is required for Basic authentication. Send a valid tenant (e.g. X-Tenant-Id header).")]
    public const string BasicAuthTenantRequired = "10019";
}
