using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Sample.ErrorCodes;

namespace Sample.Services;

/// <summary>
/// Kiểm đầu vào / kết quả cho controller demo của Sample — ném lỗi có mã để controller không tự xử lý lỗi
/// (<c>ApiResponseWrapperMiddleware</c> bọc thành <c>BaseResponse</c>).
/// </summary>
public static class SampleRequestGuard
{
    /// <summary>Không có bản ghi ⇒ <see cref="NotFoundException"/> 99404.</summary>
    public static T RequireFound<T>(T? item)
        where T : class =>
        item ?? throw new NotFoundException(BaseErrorCode.NotFound);

    /// <summary>Lệnh ghi không chạm dòng nào ⇒ <see cref="NotFoundException"/> 99404.</summary>
    public static void RequireAffected(int affectedRows)
    {
        if (affectedRows == 0)
            throw new NotFoundException(BaseErrorCode.NotFound);
    }

    /// <summary>Connection string trống ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.ConnectionStringRequired"/>; trả bản đã trim.</summary>
    public static string RequireConnectionString(string? connectionString) =>
        string.IsNullOrWhiteSpace(connectionString)
            ? throw new BadRequestException(SampleErrorCode.ConnectionStringRequired)
            : connectionString.Trim();

    /// <summary>Mật khẩu trống ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.PasswordRequired"/>.</summary>
    public static void RequirePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
            throw new BadRequestException(SampleErrorCode.PasswordRequired);
    }

    /// <summary><c>Guid.Empty</c> ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.WorkingTenantIdRequired"/>.</summary>
    public static Guid RequireWorkingTenantId(Guid workingTenantId) =>
        workingTenantId == Guid.Empty
            ? throw new BadRequestException(SampleErrorCode.WorkingTenantIdRequired)
            : workingTenantId;

    /// <summary>Request không có tenant (header <c>X-Tenant-Id</c>) ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.TenantHeaderRequired"/>.</summary>
    public static Guid RequireTenantHeader(Guid? tenantId) =>
        tenantId ?? throw new BadRequestException(SampleErrorCode.TenantHeaderRequired);

    /// <summary>Bộ lọc có nhắc tới <paramref name="field"/> ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.FilterFieldNotAllowed"/>.</summary>
    public static void RejectFilterField(string filter, string field)
    {
        if (filter.Contains(field, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException(SampleErrorCode.FilterFieldNotAllowed, new ErrorMessageArgs(field));
    }

    /// <summary>Không có bước onboarding ⇒ <see cref="NotFoundException"/> <see cref="SampleErrorCode.OnboardingStepNotFound"/>.</summary>
    public static T RequireOnboardingStep<T>(T? step, Guid id)
        where T : class =>
        step ?? throw new NotFoundException(SampleErrorCode.OnboardingStepNotFound, new ErrorMessageArgs(id));

    /// <summary>Chưa có mapping workflow ⇒ <see cref="NotFoundException"/> <see cref="SampleErrorCode.OnboardingWorkflowNotConfigured"/>.</summary>
    public static T RequireOnboardingMapping<T>(T? mapping)
        where T : class =>
        mapping ?? throw new NotFoundException(SampleErrorCode.OnboardingWorkflowNotConfigured);
}
