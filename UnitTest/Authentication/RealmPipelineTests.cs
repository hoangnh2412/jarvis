using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Authentication;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Shared.Enums;

namespace UnitTest.Authentication;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D1, D4 (T6, T9) qua pipeline HTTP thật: authentication → authorization (policy vùng)
/// → filter chỉ đọc → controller. Yêu cầu 6: phiên site nào chỉ gọi được API site đó; lỗi luôn có body <c>code</c>.
/// </summary>
public sealed class RealmPipelineTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseTestServer();
        builder.Services
            .AddAuthentication(HeaderRealmHandler.Scheme)
            .AddScheme<AuthenticationSchemeOptions, HeaderRealmHandler>(HeaderRealmHandler.Scheme, _ => { });
        builder.Services.AddRealmAuthorization();
        builder.Services.AddControllers().ConfigureApplicationPartManager(manager =>
        {
            manager.ApplicationParts.Clear();
            manager.ApplicationParts.Add(new ProbeControllersPart());
        });

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null)
            await _app.DisposeAsync();
    }

    [Theory(DisplayName = "Phiên đúng vùng gọi được API của vùng đó")]
    [InlineData(AccessTokenRealm.App, "realm-probe/app")]
    [InlineData(AccessTokenRealm.Platform, "realm-probe/platform")]
    [InlineData(AccessTokenRealm.App, "realm-probe/shared")]
    [InlineData(AccessTokenRealm.Platform, "realm-probe/shared")]
    public async Task Matching_realm_is_allowed(string realm, string path)
    {
        var response = await SendAsync(HttpMethod.Get, path, realm);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory(DisplayName = "Phiên sai vùng → 403 mã 97001 (yêu cầu 6, 8)")]
    [InlineData(AccessTokenRealm.App, "realm-probe/platform")]
    [InlineData(AccessTokenRealm.Platform, "realm-probe/app")]
    public async Task Other_realm_is_forbidden_with_scope_code(string realm, string path)
    {
        var response = await SendAsync(HttpMethod.Get, path, realm);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith(ScopeErrorCode.RealmMismatch, await ReadCodeAsync(response));
    }

    [Fact(DisplayName = "Danh tính máy (đã xác thực, không có realm) → 403 mã 97001")]
    public async Task Principal_without_realm_is_forbidden()
    {
        var response = await SendAsync(HttpMethod.Get, "realm-probe/app", HeaderRealmHandler.NoRealm);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith(ScopeErrorCode.RealmMismatch, await ReadCodeAsync(response));
    }

    [Fact(DisplayName = "Chưa đăng nhập → 401 có body mã 99401")]
    public async Task Anonymous_is_unauthorized_with_body()
    {
        var response = await SendAsync(HttpMethod.Get, "realm-probe/app", realm: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.EndsWith(BaseErrorCode.Unauthorized, await ReadCodeAsync(response));
    }

    [Fact(DisplayName = "Phiên chỉ đọc: POST → 403 mã 97004, GET vẫn qua (D4)")]
    public async Task Read_only_session_blocks_writes_end_to_end()
    {
        var write = await SendAsync(HttpMethod.Post, "realm-probe/app", AccessTokenRealm.App, readOnly: true);
        var read = await SendAsync(HttpMethod.Get, "realm-probe/app", AccessTokenRealm.App, readOnly: true);

        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
        Assert.EndsWith(ScopeErrorCode.ReadOnly, await ReadCodeAsync(write));
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact(DisplayName = "Phiên chỉ đọc vẫn gọi được endpoint công khai (đăng nhập lại)")]
    public async Task Read_only_session_can_call_anonymous_endpoint()
    {
        var response = await SendAsync(HttpMethod.Post, "realm-probe/app/login", AccessTokenRealm.App, readOnly: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? realm, bool readOnly = false)
    {
        using var request = new HttpRequestMessage(method, path);
        if (realm is not null)
            request.Headers.Add(HeaderRealmHandler.RealmHeader, realm);
        if (readOnly)
            request.Headers.Add(HeaderRealmHandler.ReadOnlyHeader, "1");
        return await _client!.SendAsync(request);
    }

    private static async Task<string> ReadCodeAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("code").GetString() ?? string.Empty;
    }

    /// <summary>Chỉ nạp các controller thăm dò của test, không nạp controller của Sample / module.</summary>
    private sealed class ProbeControllersPart : ApplicationPart, IApplicationPartTypeProvider
    {
        public override string Name => "RealmProbes";

        public IEnumerable<TypeInfo> Types =>
        [
            typeof(RealmProbeAppController).GetTypeInfo(),
            typeof(RealmProbePlatformController).GetTypeInfo(),
            typeof(RealmProbeSharedController).GetTypeInfo(),
        ];
    }

    /// <summary>
    /// Scheme test: header <c>X-Test-Realm</c> là claim realm (giá trị <see cref="NoRealm"/> = đã xác thực nhưng không có realm,
    /// như API key); <c>X-Test-ReadOnly</c> gắn <c>access_mode=readonly</c>. Không có header ⇒ chưa đăng nhập.
    /// </summary>
    private sealed class HeaderRealmHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string Scheme = "HeaderRealm";
        public const string RealmHeader = "X-Test-Realm";
        public const string ReadOnlyHeader = "X-Test-ReadOnly";
        public const string NoRealm = "none";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(RealmHeader, out var realm))
                return Task.FromResult(AuthenticateResult.NoResult());

            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) };
            if (!string.Equals(realm, NoRealm, StringComparison.Ordinal))
                claims.Add(new Claim(AccessTokenRealm.ClaimType, realm.ToString()));
            if (Request.Headers.ContainsKey(ReadOnlyHeader))
                claims.Add(new Claim(AccessTokenClaims.AccessMode, AccessTokenClaims.ReadOnlyMode));

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme)));
        }
    }
}

[Route("realm-probe/app")]
public sealed class RealmProbeAppController : AppApiControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();

    [HttpPost]
    public IActionResult Post() => Ok();

    [HttpPost("login")]
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    public IActionResult Login() => Ok();
}

[Route("realm-probe/platform")]
public sealed class RealmProbePlatformController : PlatformApiControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}

[Route("realm-probe/shared")]
public sealed class RealmProbeSharedController : SharedApiControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok();
}
