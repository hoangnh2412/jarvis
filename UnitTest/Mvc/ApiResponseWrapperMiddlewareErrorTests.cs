using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.RequestResponse;
using Platform.Modules.ImportExport.Domain.Constants;
using Platform.Mvc.ExceptionHandling;

namespace UnitTest.Mvc;

/// <summary>
/// Action trả lỗi tay (BadRequest / NotFound / Unauthorized / Forbid) ⇒ client vẫn nhận <c>code</c> + <c>error.message</c>
/// của backend trong <see cref="BaseResponse"/>, không mất câu, không nhét body vào <c>code</c>.
/// </summary>
public sealed class ApiResponseWrapperMiddlewareErrorTests
{
    private static string Code(string code) => BaseResponse.GenerateCode(code);

    [Fact]
    public async Task BadRequest_With_Message_Keeps_Message()
    {
        var body = await InvokeAsync(400, """{"message":"Thiếu tên đăng nhập hoặc mật khẩu."}""");

        Assert.Equal(Code(BaseErrorCode.BadRequest), (string?)body["code"]);
        Assert.Equal("Thiếu tên đăng nhập hoặc mật khẩu.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task BadRequest_With_Message_And_Errors_Moves_Errors_To_Data()
    {
        var body = await InvokeAsync(400, """{"message":"Mật khẩu không đạt chính sách.","errors":["Cần chữ hoa.","Cần ký tự số."]}""");

        Assert.Equal("Mật khẩu không đạt chính sách.", (string?)body["error"]?["message"]);
        Assert.Equal(["Cần chữ hoa.", "Cần ký tự số."], body["data"]!.Values<string>());
    }

    [Fact]
    public async Task BadRequest_With_Own_Code_Keeps_Code()
    {
        var body = await InvokeAsync(400, """{"code":"98301","message":"Query tenantId is required for platform org APIs."}""");

        Assert.Equal(BaseResponse.GenerateCode("98301"), (string?)body["code"]);
        Assert.Equal("Query tenantId is required for platform org APIs.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task BadRequest_With_Error_String_Uses_It_As_Message()
    {
        var body = await InvokeAsync(400, """{"Error":"Không có user demo 'x'.","Users":["a","b"]}""");

        Assert.Equal(Code(BaseErrorCode.BadRequest), (string?)body["code"]);
        Assert.Equal("Không có user demo 'x'.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task BadRequest_Already_BaseResponse_Is_Preserved()
    {
        var invalidModelState = JsonConvert.SerializeObject(new
        {
            code = Code(BaseErrorCode.Error),
            error = new { details = new[] { new { field = "Name", codes = new[] { "Required" } } } },
        });

        var body = await InvokeAsync(400, invalidModelState);

        Assert.Equal(Code(BaseErrorCode.Error), (string?)body["code"]);
        Assert.Equal("Name", (string?)body["error"]?["details"]?[0]?["field"]);
        Assert.False(string.IsNullOrWhiteSpace((string?)body["error"]?["message"]));
    }

    [Fact]
    public async Task BadRequest_Already_BaseResponse_Without_Message_Gets_Catalog_Message_And_Keeps_Data()
    {
        var invalidModelState = JsonConvert.SerializeObject(new
        {
            code = Code(BaseErrorCode.BadRequest),
            error = new { details = new[] { new { field = "Name", codes = new[] { "Required" } } } },
            data = new { hint = "x" },
        });

        var body = await InvokeAsync(400, invalidModelState);

        Assert.Equal(Code(BaseErrorCode.BadRequest), (string?)body["code"]);
        Assert.Equal("Yêu cầu không hợp lệ.", (string?)body["error"]?["message"]);
        Assert.Equal("x", (string?)body["data"]?["hint"]);
    }

    [Fact]
    public async Task BadRequest_With_Non_Numeric_Code_Uses_Http_Wrap_Code()
    {
        var body = await InvokeAsync(400, """{"code":"PasswordTooShort","message":"Mật khẩu quá ngắn."}""");

        Assert.Equal(Code(BaseErrorCode.BadRequest), (string?)body["code"]);
        Assert.Equal("Mật khẩu quá ngắn.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task BadRequest_With_Array_Body_Moves_Array_To_Data()
    {
        var body = await InvokeAsync(400, """[{"code":"PasswordTooShort","description":"Cần ít nhất 8 ký tự."}]""");

        Assert.Equal(Code(BaseErrorCode.BadRequest), (string?)body["code"]);
        Assert.Equal("Yêu cầu không hợp lệ.", (string?)body["error"]?["message"]);
        Assert.Equal("PasswordTooShort", (string?)body["data"]?[0]?["code"]);
    }

    [Fact]
    public void GetMessage_With_Too_Few_Args_Returns_Template_Instead_Of_Throwing()
    {
        var message = ErrorCodeHelper.GetMessage(ImportExportErrorCode.ImportFailedWithRowErrors, new ErrorMessageArgs());

        Assert.Equal("Import failed: {0} row(s) have validation errors.", message);
    }

    [Theory]
    [InlineData("99404", true)]
    [InlineData("Sample:10001", true)]
    [InlineData("Required", false)]
    [InlineData("9940", false)]
    [InlineData(null, false)]
    public void IsErrorCode_Accepts_Five_Digits_With_Optional_Prefix(string? code, bool expected) =>
        Assert.Equal(expected, ErrorCodeHelper.IsErrorCode(code));

    [Fact]
    public void GetMessage_Accepts_Prefixed_Code_And_Ignores_Free_Text()
    {
        Assert.Equal("Không tìm thấy dữ liệu.", ErrorCodeHelper.GetMessage(Code(BaseErrorCode.NotFound)));
        Assert.Equal(string.Empty, ErrorCodeHelper.GetMessage("The Name field is required."));
    }

    [Fact]
    public void GetMessage_Is_Safe_Under_Concurrent_Lookups()
    {
        // Tra trúng và tra trượt song song (tra trượt có thể kích hoạt dựng lại catalog) — không được ném / trả sai.
        Parallel.For(0, 2000, i =>
        {
            Assert.Equal("Không tìm thấy dữ liệu.", ErrorCodeHelper.GetMessage(BaseErrorCode.NotFound));
            // 0100x thuộc khối sản phẩm chưa module nào dùng ⇒ luôn tra trượt.
            Assert.Equal(string.Empty, ErrorCodeHelper.GetMessage((1000 + i % 7).ToString("D5")));
        });
    }

    [Fact]
    public void ErrorCode_Classes_Have_Unique_Five_Digit_Codes()
    {
        // Nạp mọi assembly Platform / Sample cạnh test (kể cả module chỉ đến qua tham chiếu bắc cầu) rồi tự gộp mã,
        // không phụ thuộc catalog đã dựng sẵn hay thứ tự chạy test.
        foreach (var path in Directory.GetFiles(AppContext.BaseDirectory, "*.dll")
                     .Where(p => Path.GetFileName(p).StartsWith("Platform.", StringComparison.Ordinal)
                                 || Path.GetFileName(p).StartsWith("Sample", StringComparison.Ordinal)))
        {
            try { Assembly.LoadFrom(path); }
            catch (BadImageFormatException) { }
        }

        var errorCodeTypes = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => !a.IsDynamic)
            .SelectMany(a =>
            {
                try { return a.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { return ex.Types.OfType<Type>(); }
            })
            .Where(t => t is { IsClass: true } && typeof(IErrorCode).IsAssignableFrom(t))
            .ToList();
        var codes = errorCodeTypes
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string))
                .Select(f => (Owner: $"{t.Name}.{f.Name}", Code: (string)f.GetRawConstantValue()!)))
            .ToList();

        Assert.Contains(errorCodeTypes, t => t.Name == "SettingErrorCode");
        Assert.Contains(errorCodeTypes, t => t.Name == "BusinessProfileErrorCode");
        Assert.All(codes, c => Assert.Matches("^[0-9]{5}$", c.Code));
        var duplicates = codes.GroupBy(c => c.Code).Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(c => c.Owner))}");
        Assert.Empty(duplicates);
    }

    [Fact]
    public async Task NotFound_ProblemDetails_Is_Not_Stuffed_Into_Code()
    {
        var body = await InvokeAsync(404, """{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"Not Found","status":404,"traceId":"00-abc-01"}""");

        Assert.Equal(Code(BaseErrorCode.NotFound), (string?)body["code"]);
        Assert.Equal("Không tìm thấy dữ liệu.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task Forbidden_With_Message_Keeps_Message()
    {
        var body = await InvokeAsync(403, """{"message":"Thiếu tenant hoặc tổ chức đang làm việc."}""");

        Assert.Equal(Code(BaseErrorCode.Forbidden), (string?)body["code"]);
        Assert.Equal("Thiếu tenant hoặc tổ chức đang làm việc.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task Unauthorized_Empty_Body_Uses_Http_Wrap_Code_And_Description()
    {
        var body = await InvokeAsync(401, string.Empty);

        Assert.Equal(Code(BaseErrorCode.Unauthorized), (string?)body["code"]);
        Assert.Equal("Chưa đăng nhập hoặc phiên đã hết hạn.", (string?)body["error"]?["message"]);
    }

    [Fact]
    public async Task Conflict_Body_Passes_Through_Unchanged()
    {
        var body = await InvokeAsync(409, """{"message":"Hệ thống đã được cài đặt."}""");

        Assert.Equal("Hệ thống đã được cài đặt.", (string?)body["message"]);
        Assert.Null(body["code"]);
    }

    [Fact]
    public async Task Unhandled_Exception_Uses_99500_And_Keeps_Message_For_Now()
    {
        var body = await InvokeThrowingAsync(new InvalidOperationException("Mã loại đơn vị đã tồn tại trong tổ chức."));

        Assert.Equal(500, body.StatusCode);
        Assert.Equal(Code(BaseErrorCode.InternalServerError), (string?)body.Json["code"]);
        Assert.Equal("Mã loại đơn vị đã tồn tại trong tổ chức.", (string?)body.Json["error"]?["message"]);
    }

    [Fact]
    public async Task BusinessException_Subclass_Does_Not_Duplicate_Message_Into_Data()
    {
        var body = await InvokeThrowingAsync(new NotFoundException(BaseErrorCode.NotFound));

        Assert.Equal(404, body.StatusCode);
        Assert.Equal(Code(BaseErrorCode.NotFound), (string?)body.Json["code"]);
        Assert.Equal("Không tìm thấy dữ liệu.", (string?)body.Json["error"]?["message"]);
        Assert.Null(body.Json["data"]);
    }

    [Fact]
    public async Task BusinessException_With_MessageArgs_Fills_Catalog_Template_And_Keeps_Content()
    {
        var content = new { failedRowCount = 3, savedCount = 0 };
        var body = await InvokeThrowingAsync(new BusinessException(
            ImportExportErrorCode.ImportFailedWithRowErrors,
            new ErrorMessageArgs(3))
        {
            Content = content,
        });

        Assert.Equal(422, body.StatusCode);
        Assert.Equal(Code(ImportExportErrorCode.ImportFailedWithRowErrors), (string?)body.Json["code"]);
        Assert.Equal("Import failed: 3 row(s) have validation errors.", (string?)body.Json["error"]?["message"]);
        Assert.Equal(3, (int?)body.Json["data"]?["failedRowCount"]);
    }

    [Fact]
    public void ErrorCode_Catalog_Has_No_Duplicate_Codes()
    {
        // ErrorCodeHelper gộp mọi IErrorCode bằng Dictionary.Add — mã trùng sẽ ném ở đây.
        var catalog = ErrorCodeHelper.GetErrorCodeCatalog();

        Assert.Equal("Không tìm thấy dữ liệu.", catalog[BaseErrorCode.NotFound]);
        Assert.All(catalog.Keys, code => Assert.Matches("^[0-9]{5}$", code));
    }

    private static async Task<(int StatusCode, JObject Json)> InvokeThrowingAsync(Exception exception)
    {
        using var activity = new Activity(nameof(ApiResponseWrapperMiddlewareErrorTests)).Start();

        var middleware = new ApiResponseWrapperMiddleware(
            Options.Create(CreateJsonOptions()),
            NullLogger<ApiResponseWrapperMiddleware>.Instance,
            _ => throw exception);

        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await middleware.InvokeAsync(context);

        return (context.Response.StatusCode, JObject.Parse(Encoding.UTF8.GetString(responseBody.ToArray())));
    }

    private static MvcNewtonsoftJsonOptions CreateJsonOptions()
    {
        var jsonOptions = new MvcNewtonsoftJsonOptions();
        jsonOptions.SerializerSettings.ContractResolver = new CamelCasePropertyNamesContractResolver();
        jsonOptions.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
        return jsonOptions;
    }

    private static async Task<JObject> InvokeAsync(int statusCode, string actionBody)
    {
        using var activity = new Activity(nameof(ApiResponseWrapperMiddlewareErrorTests)).Start();

        var middleware = new ApiResponseWrapperMiddleware(
            Options.Create(CreateJsonOptions()),
            NullLogger<ApiResponseWrapperMiddleware>.Instance,
            async context =>
            {
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsync(actionBody, Encoding.UTF8);
            });

        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        await middleware.InvokeAsync(context);

        Assert.Equal(statusCode, context.Response.StatusCode);
        var text = Encoding.UTF8.GetString(responseBody.ToArray());
        return JObject.Parse(text);
    }
}
