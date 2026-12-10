namespace UnitTest.Account;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using Platform.Modules.Account.Services;

/// <summary>
/// Helper tạo Mock&lt;UserManager&lt;TUser&gt;&gt; — pattern chuẩn vì UserManager không có interface,
/// nhưng toàn bộ member public đều <c>virtual</c> nên Moq override được qua store giả.
/// </summary>
internal static class IdentityMockHelpers
{
    public static Mock<UserManager<TUser>> MockUserManager<TUser>() where TUser : class
    {
        var store = new Mock<IUserStore<TUser>>();
        var userManager = new Mock<UserManager<TUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        userManager.Setup(m => m.AccessFailedAsync(It.IsAny<TUser>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.ResetAccessFailedCountAsync(It.IsAny<TUser>())).ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.IsLockedOutAsync(It.IsAny<TUser>())).ReturnsAsync(false);
        return userManager;
    }

    public static Mock<RoleManager<TRole>> MockRoleManager<TRole>() where TRole : class
    {
        var store = new Mock<IRoleStore<TRole>>();
        return new Mock<RoleManager<TRole>>(store.Object, null!, null!, null!, null!);
    }

    /// <summary>BR-012: không có HttpContext thật trong unit test — DeviceInfoHelper.Extract chấp nhận null.</summary>
    public static IHttpContextAccessor NoHttpContext() => new Mock<IHttpContextAccessor>().Object;

    /// <summary>BR-015: mặc định 0 (tắt giới hạn đồng thời) — test ghi đè khi cần kiểm eviction.</summary>
    public static IOptions<SessionOptions> SessionOptions(int maxConcurrentSessions = 0) =>
        Options.Create(new SessionOptions { MaxConcurrentSessions = maxConcurrentSessions });
}
