using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Platform.Authentication;
using Platform.Authentication.Realms;

namespace UnitTest.Infrastructure;

/// <summary>Scheme test: mọi request đã đăng nhập với một realm cố định — cho host test có controller theo vùng.</summary>
internal static class TestRealmAuthentication
{
    public const string Scheme = "TestRealm";

    public static IServiceCollection AddAppRealm(IServiceCollection services) => Add(services, AccessTokenRealm.App);

    public static IServiceCollection Add(IServiceCollection services, string realm)
    {
        services
            .AddAuthentication(Scheme)
            .AddScheme<TestRealmOptions, TestRealmHandler>(Scheme, options => options.Realm = realm);
        services.AddRealmAuthorization();
        return services;
    }

    internal sealed class TestRealmOptions : AuthenticationSchemeOptions
    {
        public string Realm { get; set; } = AccessTokenRealm.App;
    }

    internal sealed class TestRealmHandler(
        IOptionsMonitor<TestRealmOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : AuthenticationHandler<TestRealmOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim(AccessTokenRealm.ClaimType, Options.Realm),
            ],
            Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
