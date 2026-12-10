using Microsoft.AspNetCore.Http;

namespace Platform.Modules.Account.Services;

/// <summary>Trích User-Agent + IP từ HttpContext để ghi vào UserSession.DeviceInfo.</summary>
internal static class DeviceInfoHelper
{
    public static string? Extract(HttpContext? context)
    {
        if (context is null)
            return null;

        var userAgent = context.Request.Headers.UserAgent.ToString();
        var ip = context.Connection.RemoteIpAddress?.ToString();
        if (string.IsNullOrWhiteSpace(userAgent) && string.IsNullOrWhiteSpace(ip))
            return null;

        return string.IsNullOrWhiteSpace(ip) ? userAgent : $"{ip} {userAgent}".Trim();
    }
}
