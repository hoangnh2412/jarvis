using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Sample.ErrorCodes;

namespace Sample.Services;

/// <summary>
/// Kịch bản lỗi nghiệp vụ demo (HTTP 422) cho <c>/users/demo-422/*</c> — lỗi ném ở tầng service, controller chỉ gọi.
/// </summary>
public static class SampleDemoScenarios
{
    public static void StaleWrite() =>
        throw new BusinessException(SampleErrorCode.DemoStaleWrite, systemMessage: "RowVersion: expected 3, actual 5");

    public static void CaptchaRequired() =>
        throw new BusinessException(BaseErrorCode.CaptchaIsRequired, systemMessage: "Captcha token missing on request.");

    public static void WithContent() =>
        throw new BusinessException(
            SampleErrorCode.DemoCaptchaRequired,
            content: new { RequiredAction = "verify_captcha", ChallengeUrl = "/captcha/challenge-abc" },
            systemMessage: "Client should open ChallengeUrl and retry.");

    /// <summary><c>a</c> ⇒ <see cref="SampleErrorCode.DemoLogicStep001"/>, <c>b</c> ⇒ <see cref="SampleErrorCode.DemoLogicStep002"/>, khác ⇒ <see cref="SampleErrorCode.DemoCaptchaRequired"/>.</summary>
    public static void TwoThrowSites(string branch)
    {
        if (string.Equals(branch, "a", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(SampleErrorCode.DemoLogicStep001, systemMessage: "Lần A: dừng tại bước kiểm tra nghiệp vụ đầu tiên.");

        if (string.Equals(branch, "b", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(SampleErrorCode.DemoLogicStep002, systemMessage: "Lần B: dừng tại bước kiểm tra nghiệp vụ thứ hai.");

        throw new BusinessException(
            SampleErrorCode.DemoCaptchaRequired,
            systemMessage: $"Chỉ dùng branch=a hoặc branch=b; nhận được '{branch}'.");
    }
}
