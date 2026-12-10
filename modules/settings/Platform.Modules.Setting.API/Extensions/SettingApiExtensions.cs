using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Modules.Setting.API.Services;
using Platform.Modules.Setting.Services;
using Platform.Modules.Setting.API.Controllers;
using Platform.Modules.Setting.Extensions;

namespace Platform.Modules.Setting.API.Extensions;

/// <summary>
/// Đăng ký HTTP API sẵn của module Setting vào host ASP.NET Core (opt-in).
/// </summary>
public static class SettingApiExtensions
{
    /// <summary>
    /// Expose controller CRUD/form/groups tại <c>api/v{version}/settings</c> (site App, cấu hình tenant)
    /// và <c>api/v{version}/platform/settings</c> (site Platform, cấu hình chung) — ADR 2026-11-19 D1, D6.
    /// </summary>
    /// <param name="builder">Builder fluent sau <c>AddCoreSetting()</c>.</param>
    /// <returns>Chính builder để gọi fluent tiếp.</returns>
    public static PlatformSettingBuilder UseHttpApi(this PlatformSettingBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // AddControllers đã gọi ở host (vd. AddCoreJson) — gọi lại để lấy IMvcBuilder và gắn ApplicationPart.
        builder.HostBuilder.Services
            .AddControllers()
            .AddApplicationPart(typeof(SettingController).Assembly);

        // Phiên Platform đọc / ghi cấu hình Platform (/platform/settings); phiên App đọc / ghi cấu hình tenant (/settings).
        builder.HostBuilder.Services.AddHttpContextAccessor();
        builder.HostBuilder.Services.Replace(ServiceDescriptor.Scoped<ISettingScope, RealmSettingScope>());

        return builder;
    }
}
