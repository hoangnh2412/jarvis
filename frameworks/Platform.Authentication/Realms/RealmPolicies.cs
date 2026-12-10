namespace Platform.Authentication.Realms;

/// <summary>Tên policy theo vùng đăng nhập (claim <c>realm</c>).</summary>
public static class RealmPolicies
{
    /// <summary>Chỉ phiên App (<c>realm=app</c>).</summary>
    public const string App = "Realm.App";

    /// <summary>Chỉ phiên Platform (<c>realm=platform</c>).</summary>
    public const string Platform = "Realm.Platform";

    /// <summary>Phiên App hoặc Platform — dùng cho API dùng chung (danh sách đóng).</summary>
    public const string Any = "Realm.Any";
}
