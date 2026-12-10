using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.RequestResponse;

namespace Platform.Authentication.Realms;

/// <summary>
/// Ghi body lỗi <see cref="BaseResponse"/> (<c>code</c> + <c>error.message</c>) cho middleware / authorization
/// chạy trước <c>ApiResponseWrapperMiddleware</c>.
/// </summary>
public static class ScopeErrorResponse
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static async Task WriteAsync(HttpContext context, int statusCode, string code)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Response.HasStarted)
            return;

        var response = Create(code);
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions), context.RequestAborted)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Body lỗi <see cref="BaseResponse"/> theo mã (câu = <c>Description</c> trong catalog mã lỗi).
    /// Không phụ thuộc <see cref="Activity.Current"/> (có thể null ngoài pipeline OTEL).
    /// </summary>
    public static BaseResponse Create(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        var activity = Activity.Current;
        return new BaseResponse
        {
            TraceId = activity?.TraceId.ToString(),
            SpanId = activity?.SpanId.ToString(),
            TraceParent = activity is null ? null : $"00-{activity.TraceId}-{activity.SpanId}-01",
            Timestamp = DateTime.UtcNow,
            Code = BaseResponse.GenerateCode(code),
            Error = new BaseResponseError(ErrorCodeHelper.GetMessage(code)),
        };
    }
}
