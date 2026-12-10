using System.Net;
using System.Text;
using Platform.Common.Constants;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.RequestResponse;
using Platform.Mvc.Extensions;
using Platform.OpenTelemetry.SemanticConventions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Platform.Mvc.ExceptionHandling;

public class ApiResponseWrapperMiddleware(
    IOptions<MvcNewtonsoftJsonOptions> jsonOption,
    ILogger<ApiResponseWrapperMiddleware> logger,
    RequestDelegate next)
{
    private readonly MvcNewtonsoftJsonOptions _jsonOption = jsonOption.Value;
    private readonly ILogger<ApiResponseWrapperMiddleware> _logger = logger;
    private readonly RequestDelegate _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var requestBody = await context.Request.GetRequestBodyAsync();
        var originalResponseBodyStream = context.Response.Body;

        using var stream = new MemoryStream();

        try
        {
            context.Response.Body = stream;
            await _next(context);

            if (context.Response.HasStarted)
                return;

            // Non-JSON payloads (XML, plain text, binary files) pass through untouched:
            // wrapping them in the JSON envelope would corrupt downloads and TVAN XML.
            var contentType = context.Response.ContentType;
            var isJson = string.IsNullOrEmpty(contentType)
                || contentType.Contains("json", StringComparison.OrdinalIgnoreCase);
            if (!isJson)
            {
                context.Response.Body = originalResponseBodyStream;
                context.Response.ContentLength = stream.Length;
                stream.Position = 0;
                await stream.CopyToAsync(originalResponseBodyStream);
                return;
            }

            var responseBody = await HttpContextExtension.ReadResponseBodyStreamAsync(stream);
            context.Response.Body = originalResponseBodyStream;
            context.Response.ContentType = ContentTypes.Json;

            var responseContent = GenerateResponseContent(context, responseBody);
            context.Response.ContentLength = Encoding.UTF8.GetByteCount(responseContent);
            await context.Response.WriteAsync(responseContent);
        }
        catch (Exception ex)
        {
            if (ex is BusinessException businessException)
            {
                if (businessException.InnerException is null)
                {
                    _logger.LogError(businessException, $"{ExceptionAttributes.Source}.{ExceptionAttributes.Type}: [{ExceptionAttributes.Code}] {ExceptionAttributes.Message} - {ExceptionAttributes.SystemMessage}\n{ExceptionAttributes.StackTrace}",
                        businessException.Source,
                        businessException.GetType().Name,
                        businessException.Code,
                        businessException.Message,
                        businessException.SystemMessage,
                        businessException.StackTrace);
                }
                else
                {
                    _logger.LogError(businessException, $"{ExceptionAttributes.Source}.{ExceptionAttributes.Type}: [{ExceptionAttributes.Code}] {ExceptionAttributes.Message} - {ExceptionAttributes.SystemMessage}\n{ExceptionAttributes.StackTrace}\nInnerException: {ExceptionAttributes.InnerSource}.{ExceptionAttributes.InnerType}: [{ExceptionAttributes.InnerCode}] {ExceptionAttributes.InnerMessage}\n{ExceptionAttributes.InnerStackTrace}",
                        businessException.Source,
                        businessException.GetType().Name,
                        businessException.Code,
                        businessException.Message,
                        businessException.SystemMessage,
                        businessException.StackTrace,
                        businessException.InnerException.Source,
                        businessException.InnerException.GetType().Name,
                        businessException.InnerException.HResult,
                        businessException.InnerException.Message,
                        businessException.InnerException.StackTrace);
                }
            }
            else
            {
                if (ex.InnerException is null)
                {
                    _logger.LogError(ex, $"{ExceptionAttributes.Source}.{ExceptionAttributes.Type}: {ExceptionAttributes.Message}\n{ExceptionAttributes.StackTrace}",
                        ex.Source,
                        ex.GetType().Name,
                        ex.Message,
                        ex.StackTrace);
                }
                else
                {
                    _logger.LogError(ex, $"{ExceptionAttributes.Source}.{ExceptionAttributes.Type}: {ExceptionAttributes.Message}\n{ExceptionAttributes.StackTrace}\nnInnerException: {ExceptionAttributes.InnerSource}.{ExceptionAttributes.InnerType}: [{ExceptionAttributes.InnerCode}] {ExceptionAttributes.InnerMessage}\n{ExceptionAttributes.InnerStackTrace}",
                        ex.Source,
                        ex.GetType().Name,
                        ex.Message,
                        ex.StackTrace,
                        ex.InnerException.Source,
                        ex.InnerException.GetType().Name,
                        ex.InnerException.HResult,
                        ex.InnerException.Message,
                        ex.InnerException.StackTrace);
                }
            }

            if (context.Response.HasStarted)
                return;

            var responseContent = GenerateResponseContent(context, ex);
            var responseBody = JsonConvert.SerializeObject(responseContent.Item1, _jsonOption.SerializerSettings);
            context.Response.StatusCode = responseContent.Item2.GetHashCode();
            context.Response.ContentLength = Encoding.UTF8.GetByteCount(responseBody);
            context.Response.ContentType = ContentTypes.Json;
            context.Response.Body = originalResponseBodyStream;
            await context.Response.WriteAsync(responseBody);
        }
    }

    private static (BaseResponse, HttpStatusCode) GenerateResponseContent(HttpContext context, Exception ex)
    {
        // shortcut: lỗi chưa map (không thuộc họ BusinessException) tạm giữ ex.Message cho người dùng — đổi sang Description của 99500 + ex.Message vào systemMessage khi service hết ném exception hệ thống cho lỗi nghiệp vụ.
        var (response, httpStatusCode) = (new BaseResponse(BaseErrorCode.InternalServerError, new BaseResponseError(ex.Message, null)), HttpStatusCode.InternalServerError);

        if (ex is BusinessException)
            (response, httpStatusCode) = ParseStatusCode<BusinessException>(ex);

        if (ex is ConflictException)
            (response, httpStatusCode) = ParseStatusCode<ConflictException>(ex);

        if (ex is NotFoundException)
            (response, httpStatusCode) = ParseStatusCode<NotFoundException>(ex);

        if (ex is BadRequestException)
            (response, httpStatusCode) = ParseStatusCode<BadRequestException>(ex);

        if (ex is ForbiddenException)
            (response, httpStatusCode) = ParseStatusCode<ForbiddenException>(ex);

        if (ex is UnauthorizedException)
            (response, httpStatusCode) = ParseStatusCode<UnauthorizedException>(ex);

        // if (ex is RateLimitedException rlEx)
        // {
        //     context.Response.Headers[HeaderConstants.RateLimitLimit] = rlEx.Limit.ToString();
        //     context.Response.Headers[HeaderConstants.RateLimitReset] = rlEx.RetryAfter.ToString();
        //     context.Response.Headers[HeaderConstants.RateLimitRemaining] = "0";
        //     (response, httpStatusCode) = ParseStatusCode<RateLimitedException>(rlEx);
        // }

        return (response, httpStatusCode);
    }

    private static (BaseResponse, HttpStatusCode) ParseStatusCode<T>(Exception ex) where T : BusinessException
    {
        if (ex is T businessException)
        {
            if (businessException.Content == null)
                return (new BaseResponse(businessException.Code, new BaseResponseError(businessException.Message, businessException.SystemMessage)), businessException.HttpStatusCode);

            return (new BaseResponse<object>(businessException.Code, businessException.Content, new BaseResponseError(businessException.Message, businessException.SystemMessage)), businessException.HttpStatusCode);
        }

        return (new BaseResponse(BaseErrorCode.InternalServerError, new BaseResponseError(ex.Message, null)), HttpStatusCode.InternalServerError);
    }

    private string GenerateResponseContent(HttpContext context, string content)
    {
        if (context.Response.StatusCode == HttpStatusCode.OK.GetHashCode())
            return ParseSuccessContent(context, content);

        var statusCodes = new int[] { HttpStatusCode.BadRequest.GetHashCode(), HttpStatusCode.Unauthorized.GetHashCode(), HttpStatusCode.Forbidden.GetHashCode(), HttpStatusCode.NotFound.GetHashCode() };
        if (statusCodes.Contains(context.Response.StatusCode))
            return ParseErrorContent(content, context.Response.StatusCode);

        return content;
    }

    private string ParseSuccessContent(HttpContext context, string content)
    {
        var response = new BaseResponse<object>(BaseErrorCode.OK);

        if (!string.IsNullOrEmpty(content))
            response.Data = JsonConvert.DeserializeObject<object>(content, _jsonOption.SerializerSettings);

        return JsonConvert.SerializeObject(response, _jsonOption.SerializerSettings);
    }

    /// <summary>
    /// Body lỗi của action trả tay (<c>BadRequest</c> / <c>Unauthorized</c> / <c>Forbid</c> / <c>NotFound</c>) → <see cref="BaseResponse"/>
    /// có <c>code</c> + <c>error.message</c>, để client hiển thị nguyên câu backend. Body đã là <see cref="BaseResponse"/> thì giữ nguyên.
    /// Body không có mã đúng format (5 chữ số) ⇒ mã <c>99{status}</c>; không có câu do người viết đặt ⇒ <c>Description</c> của mã trong catalog.
    /// Body là mảng (vd. <c>BadRequest(result.Errors)</c>) ⇒ mảng đi ở <c>data</c>.
    /// </summary>
    private string ParseErrorContent(string content, int statusCode)
    {
        var token = ParseJsonToken(content);
        var body = token as JObject;
        var isBaseResponse = body?.GetValue("error", StringComparison.OrdinalIgnoreCase) is JObject;
        if (isBaseResponse)
            return NormalizeBaseResponse(content, statusCode);

        var bodyCode = ReadString(body, "code");
        var code = ErrorCodeHelper.IsErrorCode(bodyCode) ? bodyCode! : HttpStatusErrorCode(statusCode);
        // `title` của ProblemDetails là reason phrase tự sinh ⇒ chỉ dùng khi catalog không có câu cho mã.
        var message = token?.Type == JTokenType.String
            ? token.Value<string>()
            : ReadString(body, "message", "error", "detail") ?? CatalogMessage(code) ?? ReadString(body, "title");
        var error = string.IsNullOrWhiteSpace(message) ? null : new BaseResponseError(message);
        var errors = token is JArray ? token : body?.GetValue("errors", StringComparison.OrdinalIgnoreCase);

        BaseResponse response = errors is null
            ? new BaseResponse(code, error)
            : new BaseResponse<object>(code, error) { Data = errors };
        return JsonConvert.SerializeObject(response, _jsonOption.SerializerSettings);
    }

    /// <summary>
    /// Body đã là <see cref="BaseResponse"/> (vd. lỗi model 400): giữ <c>data</c>; mã sai format ⇒ <c>99{status}</c>;
    /// <c>error.message</c> trống ⇒ câu catalog của mã, rồi của <c>99{status}</c>.
    /// </summary>
    private string NormalizeBaseResponse(string content, int statusCode)
    {
        var response = JsonConvert.DeserializeObject<BaseResponse<object>>(content, _jsonOption.SerializerSettings)!;
        var statusCode99 = HttpStatusErrorCode(statusCode);
        if (!ErrorCodeHelper.IsErrorCode(response.Code))
            response.Code = BaseResponse.GenerateCode(statusCode99);

        response.Error ??= new BaseResponseError();
        if (string.IsNullOrWhiteSpace(response.Error.Message))
            response.Error.Message = CatalogMessage(response.Code!) ?? CatalogMessage(statusCode99);

        // Không có data ⇒ giữ hình dạng BaseResponse (không thêm "data": null).
        BaseResponse output = response.Data is not null
            ? response
            : new BaseResponse
            {
                TraceId = response.TraceId,
                SpanId = response.SpanId,
                TraceParent = response.TraceParent,
                Timestamp = response.Timestamp,
                Code = response.Code,
                Error = response.Error,
            };
        return JsonConvert.SerializeObject(output, _jsonOption.SerializerSettings);
    }

    private static string HttpStatusErrorCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => BaseErrorCode.BadRequest,
        StatusCodes.Status401Unauthorized => BaseErrorCode.Unauthorized,
        StatusCodes.Status403Forbidden => BaseErrorCode.Forbidden,
        StatusCodes.Status404NotFound => BaseErrorCode.NotFound,
        _ => BaseErrorCode.Error,
    };

    private static string? CatalogMessage(string code)
    {
        var message = ErrorCodeHelper.GetMessage(code);
        return string.IsNullOrWhiteSpace(message) ? null : message;
    }

    private JToken? ParseJsonToken(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        try
        {
            return JToken.Parse(content);
        }
        catch (JsonReaderException)
        {
            // Body text/plain (vd. BadRequest("...")) — chính chuỗi đó là câu lỗi.
            return new JValue(content);
        }
    }

    private static string? ReadString(JObject? body, params string[] names)
    {
        foreach (var name in names)
        {
            var value = body?.GetValue(name, StringComparison.OrdinalIgnoreCase);
            var isText = value?.Type is JTokenType.String or JTokenType.Integer;
            if (isText && !string.IsNullOrWhiteSpace(value!.ToString()))
                return value.ToString();
        }

        return null;
    }
}