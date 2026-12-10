namespace Platform.Modules.Account.Services;

/// <summary>
/// Cấu hình phiên đăng nhập. Bind từ <c>Session</c> trong appsettings.
/// BR-015: giới hạn phiên đồng thời.
/// </summary>
public sealed class SessionOptions
{
    public const string SectionName = "Session";

    /// <summary>Số phiên đồng thời tối đa mỗi user mỗi realm. 0 = không giới hạn.</summary>
    public int MaxConcurrentSessions { get; set; }
}
