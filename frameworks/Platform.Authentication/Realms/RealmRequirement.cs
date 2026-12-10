using Microsoft.AspNetCore.Authorization;

namespace Platform.Authentication.Realms;

/// <summary>Principal phải đăng nhập và mang claim <c>realm</c> thuộc <see cref="Realms"/>.</summary>
public sealed class RealmRequirement(params string[] realms) : IAuthorizationRequirement
{
    public IReadOnlyCollection<string> Realms { get; } = realms;
}
