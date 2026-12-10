using Platform.Authentication;

namespace Platform.Modules.Account;

/// <summary>Alias module Account — giá trị SSOT nằm ở <see cref="AccessTokenRealm"/>.</summary>
public static class AccountRealms
{
    public const string App = AccessTokenRealm.App;

    public const string Platform = AccessTokenRealm.Platform;
}
