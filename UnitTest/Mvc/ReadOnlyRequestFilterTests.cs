using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platform.Authentication;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.DDD.Domain.Shared.RequestResponse;

namespace UnitTest.Mvc;

/// <summary>ADR 2026-11-19 realm-scope-lock D4 (T9): request chỉ đọc chặn phương thức ghi, trừ <c>[AllowWhenReadOnly]</c>.</summary>
public sealed class ReadOnlyRequestFilterTests
{
    [Fact(DisplayName = "Phiên chỉ đọc: POST → 403 mã 97004 + câu catalog, action không chạy")]
    public async Task Read_only_session_blocks_post()
    {
        var (context, executed) = await RunAsync(HttpMethods.Post, nameof(FakeController.Write), readOnlyClaim: true);

        Assert.False(executed);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(StatusCodes.Status403Forbidden, result.StatusCode);
        var body = Assert.IsType<BaseResponse>(result.Value);
        Assert.EndsWith(ScopeErrorCode.ReadOnly, body.Code);
        Assert.Equal(ErrorCodeHelper.GetMessage(ScopeErrorCode.ReadOnly), body.Error?.Message);
        Assert.False(string.IsNullOrWhiteSpace(body.Error?.Message));
    }

    [Theory(DisplayName = "Phiên chỉ đọc: GET / HEAD / OPTIONS qua")]
    [InlineData("GET")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    public async Task Read_only_session_allows_read_methods(string method)
    {
        var (context, executed) = await RunAsync(method, nameof(FakeController.Write), readOnlyClaim: true);

        Assert.True(executed);
        Assert.Null(context.Result);
    }

    [Theory(DisplayName = "Phiên chỉ đọc: action [AllowWhenReadOnly] qua với phương thức ghi")]
    [InlineData("POST")]
    [InlineData("PUT")]
    public async Task Read_only_session_allows_marked_action(string method)
    {
        var (context, executed) = await RunAsync(method, nameof(FakeController.Exempt), readOnlyClaim: true);

        Assert.True(executed);
        Assert.Null(context.Result);
    }

    [Fact(DisplayName = "Đích khoá ghi (RequestReadOnly.Mark) cũng chặn PUT")]
    public async Task Target_write_locked_blocks_put()
    {
        var (context, executed) = await RunAsync(HttpMethods.Put, nameof(FakeController.Write), readOnlyClaim: false, markReadOnly: true);

        Assert.False(executed);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(context.Result).StatusCode);
    }

    [Fact(DisplayName = "Phiên chỉ đọc: endpoint công khai (đăng nhập lại) qua")]
    public async Task Read_only_session_allows_anonymous_endpoint()
    {
        var (context, executed) = await RunAsync(HttpMethods.Post, nameof(FakeController.Write), readOnlyClaim: true, anonymous: true);

        Assert.True(executed);
        Assert.Null(context.Result);
    }

    [Fact(DisplayName = "Phiên thường: POST qua")]
    public async Task Normal_session_allows_post()
    {
        var (context, executed) = await RunAsync(HttpMethods.Post, nameof(FakeController.Write), readOnlyClaim: false);

        Assert.True(executed);
        Assert.Null(context.Result);
    }

    [Fact(DisplayName = "AddRealmAuthorization đăng ký filter toàn cục, chạy trước kiểm model")]
    public void AddRealmAuthorization_registers_global_filter()
    {
        using var provider = new ServiceCollection().AddLogging().AddRealmAuthorization().BuildServiceProvider();

        var filters = provider.GetRequiredService<IOptions<MvcOptions>>().Value.Filters;

        var filter = Assert.Single(filters.OfType<TypeFilterAttribute>(), item => item.ImplementationType == typeof(ReadOnlyRequestFilter));
        Assert.True(filter.Order < -2000);
    }

    private static async Task<(ActionExecutingContext Context, bool Executed)> RunAsync(
        string method,
        string action,
        bool readOnlyClaim,
        bool markReadOnly = false,
        bool anonymous = false)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(AccessTokenRealm.ClaimType, AccessTokenRealm.App),
        };
        if (readOnlyClaim)
            claims.Add(new Claim(AccessTokenClaims.AccessMode, AccessTokenClaims.ReadOnlyMode));

        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer")) };
        httpContext.Request.Method = method;
        if (markReadOnly)
            RequestReadOnly.Mark(httpContext);

        var descriptor = new ControllerActionDescriptor
        {
            ControllerTypeInfo = typeof(FakeController).GetTypeInfo(),
            MethodInfo = typeof(FakeController).GetMethod(action)!,
            ActionName = action,
            ControllerName = "Fake",
            EndpointMetadata = anonymous ? [new AllowAnonymousAttribute()] : [],
        };
        var actionContext = new ActionContext(httpContext, new RouteData(), descriptor);
        var context = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?>(), new FakeController());

        var executed = false;
        await new ReadOnlyRequestFilter().OnActionExecutionAsync(context, () =>
        {
            executed = true;
            return Task.FromResult(new ActionExecutedContext(actionContext, [], context.Controller));
        });
        return (context, executed);
    }

    private sealed class FakeController : ControllerBase
    {
        public IActionResult Write() => Ok();

        [AllowWhenReadOnly]
        public IActionResult Exempt() => Ok();
    }
}
