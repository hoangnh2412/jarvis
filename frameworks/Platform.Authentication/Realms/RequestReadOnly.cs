using Microsoft.AspNetCore.Http;

namespace Platform.Authentication.Realms;

/// <summary>
/// Request chỉ đọc: phiên mang <c>access_mode=readonly</c> hoặc phạm vi đích đang khoá ghi (đánh dấu bởi middleware phạm vi).
/// </summary>
public static class RequestReadOnly
{
    private const string ItemKey = "Platform.Scope.ReadOnly";

    public static void Mark(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Items[ItemKey] = true;
    }

    public static bool IsReadOnly(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return AccessTokenClaims.IsReadOnly(context.User)
            || (context.Items.TryGetValue(ItemKey, out var flag) && flag is true);
    }
}
