using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Platform.Authentication;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Shared.Enums;

namespace UnitTest.Authentication;

/// <summary>ADR 2026-11-19 realm-scope-lock D1 (T6): phiên sai vùng bị từ chối, body 403 có mã <c>97001</c>.</summary>
public sealed class RealmAuthorizationTests
{
    private static ClaimsPrincipal Principal(string? realm)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()) };
        if (realm is not null)
            claims.Add(new Claim(AccessTokenRealm.ClaimType, realm));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
    }

    private static async Task<bool> AuthorizeAsync(ClaimsPrincipal user, string policy)
    {
        var services = new ServiceCollection().AddLogging().AddRealmAuthorization().BuildServiceProvider();
        var authorization = services.GetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(user, resource: null, policy);
        return result.Succeeded;
    }

    [Theory]
    [InlineData(AccessTokenRealm.App, RealmPolicies.App, true)]
    [InlineData(AccessTokenRealm.App, RealmPolicies.Platform, false)]
    [InlineData(AccessTokenRealm.Platform, RealmPolicies.Platform, true)]
    [InlineData(AccessTokenRealm.Platform, RealmPolicies.App, false)]
    [InlineData(AccessTokenRealm.App, RealmPolicies.Any, true)]
    [InlineData(AccessTokenRealm.Platform, RealmPolicies.Any, true)]
    public async Task Realm_policy_matches_token_realm(string realm, string policy, bool expected)
    {
        Assert.Equal(expected, await AuthorizeAsync(Principal(realm), policy));
    }

    [Theory]
    [InlineData(RealmPolicies.App)]
    [InlineData(RealmPolicies.Platform)]
    [InlineData(RealmPolicies.Any)]
    public async Task Principal_without_realm_is_rejected(string policy)
    {
        Assert.False(await AuthorizeAsync(Principal(realm: null), policy));
    }

    [Theory]
    [InlineData(RealmPolicies.App)]
    [InlineData(RealmPolicies.Platform)]
    public async Task Anonymous_is_rejected(string policy)
    {
        Assert.False(await AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity()), policy));
    }

    [Fact]
    public async Task Realm_mismatch_writes_403_with_scope_code()
    {
        var context = CreateHttpContext();
        var policy = new AuthorizationPolicyBuilder().AddRequirements(new RealmRequirement(AccessTokenRealm.Platform)).Build();
        var failure = AuthorizationFailure.Failed([new RealmRequirement(AccessTokenRealm.Platform)]);

        await new RealmAuthorizationResultHandler().HandleAsync(
            _ => Task.CompletedTask,
            context,
            policy,
            PolicyAuthorizationResult.Forbid(failure));

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.EndsWith(ScopeErrorCode.RealmMismatch, ReadCode(context));
    }

    [Fact]
    public async Task Other_policy_failure_writes_403_with_forbidden_code()
    {
        var context = CreateHttpContext();
        var policy = new AuthorizationPolicyBuilder().RequireClaim("permission").Build();

        await new RealmAuthorizationResultHandler().HandleAsync(
            _ => Task.CompletedTask,
            context,
            policy,
            PolicyAuthorizationResult.Forbid());

        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.EndsWith(BaseErrorCode.Forbidden, ReadCode(context));
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IAuthenticationService, ForbidOnlyAuthenticationService>()
            .BuildServiceProvider();
        return new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() },
        };
    }

    private static string ReadCode(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = JsonDocument.Parse(context.Response.Body);
        return document.RootElement.GetProperty("code").GetString() ?? string.Empty;
    }

    /// <summary>Forbid / Challenge chỉ đặt status như JwtBearer — không redirect.</summary>
    private sealed class ForbidOnlyAuthenticationService : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(AuthenticateResult.NoResult());

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) =>
            Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) =>
            Task.CompletedTask;
    }
}
