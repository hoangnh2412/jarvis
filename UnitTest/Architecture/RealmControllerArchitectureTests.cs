using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;

namespace UnitTest.Architecture;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D1: mỗi controller thuộc đúng một vùng (App / Platform / dùng chung),
/// trừ danh sách đóng các controller công khai. Thêm ngoại lệ phải sửa danh sách ở đây.
/// </summary>
public sealed class RealmControllerArchitectureTests
{
    private const string PlatformRoutePrefix = "api/v{version:apiVersion}/platform/";

    /// <summary>Controller không thuộc vùng nào: đăng nhập, danh mục đăng nhập, cài đặt hệ thống, demo scheme của Sample.</summary>
    private static readonly HashSet<string> PublicControllers = new(StringComparer.Ordinal)
    {
        "PlatformLoginCatalogController",
        "SystemInstallController",
        "AuthenticationController",
        "AuthProbeController",
        "AuthorizationDemoController",
        "ExpenseSampleController",
    };

    /// <summary>Controller dùng chung hai vùng.</summary>
    private static readonly HashSet<string> SharedControllers = new(StringComparer.Ordinal)
    {
        "MeV1Controller",
    };

    /// <summary>Action công khai bên trong controller có vùng.</summary>
    private static readonly HashSet<string> AnonymousActions = new(StringComparer.Ordinal)
    {
        "AppAccountController.Login",
        "AppAccountController.Refresh",
        "PlatformAccountController.Login",
    };

    /// <summary>
    /// Action ghi vẫn chạy khi request chỉ đọc — ADR 2026-11-19 realm-scope-lock D4: đăng xuất, làm mới phiên, đổi mật khẩu,
    /// đánh dấu đã đọc / chưa đọc, xuất Excel (POST). Thêm ngoại lệ phải sửa danh sách ở đây.
    /// </summary>
    private static readonly HashSet<string> AllowWhenReadOnlyActions = new(StringComparer.Ordinal)
    {
        "AppAccountController.Logout",
        "AppAccountController.Refresh",
        "AppAccountController.ChangePassword",
        "NotificationsController.MarkRead",
        "NotificationsController.MarkUnread",
        "NotificationsController.MarkAllRead",
        "ExcelController.Export",
    };

    private static readonly Type[] RealmBases =
    [
        typeof(AppApiControllerBase),
        typeof(PlatformApiControllerBase),
        typeof(SharedApiControllerBase),
    ];

    private static readonly Assembly[] ControllerAssemblies =
    [
        typeof(Sample.Controllers.StudentController).Assembly,
        typeof(Platform.Modules.Account.Api.Controllers.AppAccountController).Assembly,
        typeof(Platform.Modules.IdentityAdmin.Api.Controllers.PlatformRolesController).Assembly,
        typeof(Platform.Orgs.Api.Controllers.PlatformOrgController).Assembly,
        typeof(Platform.Tenants.Api.Controllers.PlatformTenantController).Assembly,
        typeof(Platform.Modules.Files.API.Controllers.FileController).Assembly,
        typeof(Platform.Modules.ImportExport.API.Controllers.ExcelController).Assembly,
        typeof(Module.Notifications.Controllers.NotificationsController).Assembly,
        typeof(Platform.OrgStructure.Api.Controllers.OrgStructureController).Assembly,
        typeof(Platform.Modules.Setting.API.Controllers.SettingController).Assembly,
        typeof(Platform.Modules.BusinessProfile.Api.Controllers.BusinessProfileController).Assembly,
    ];

    private static IReadOnlyList<Type> Controllers() =>
        ControllerAssemblies
            .Distinct()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();

    private static Type? RealmBaseOf(Type controller) =>
        RealmBases.SingleOrDefault(realmBase => realmBase.IsAssignableFrom(controller));

    private static string RouteOf(Type controller) =>
        controller.GetCustomAttribute<RouteAttribute>()?.Template ?? string.Empty;

    [Fact]
    public void Controllers_are_discovered()
    {
        Assert.True(Controllers().Count >= 40);
    }

    [Fact]
    public void Every_controller_belongs_to_exactly_one_realm_or_is_public()
    {
        var violations = Controllers()
            .Where(controller => RealmBaseOf(controller) is null && !PublicControllers.Contains(controller.Name))
            .Select(controller => controller.FullName)
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Public_controllers_do_not_inherit_a_realm_base()
    {
        var violations = Controllers()
            .Where(controller => PublicControllers.Contains(controller.Name) && RealmBaseOf(controller) is not null)
            .Select(controller => controller.FullName)
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Platform_route_matches_platform_realm()
    {
        var violations = Controllers()
            .Where(controller => !PublicControllers.Contains(controller.Name))
            .Where(controller =>
            {
                var isPlatformRoute = RouteOf(controller).StartsWith(PlatformRoutePrefix, StringComparison.OrdinalIgnoreCase);
                var isPlatformBase = typeof(PlatformApiControllerBase).IsAssignableFrom(controller);
                return isPlatformRoute != isPlatformBase;
            })
            .Select(controller => $"{controller.Name} → {RouteOf(controller)}")
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Shared_realm_is_a_closed_list()
    {
        var shared = Controllers()
            .Where(controller => typeof(SharedApiControllerBase).IsAssignableFrom(controller))
            .Select(controller => controller.Name)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(SharedControllers.OrderBy(name => name), shared.OrderBy(name => name));
    }

    [Fact]
    public void Anonymous_actions_in_realm_controllers_are_a_closed_list()
    {
        var anonymous = Controllers()
            .Where(controller => RealmBaseOf(controller) is not null)
            .SelectMany(controller => controller
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
                .Select(method => $"{controller.Name}.{method.Name}"))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(AnonymousActions.OrderBy(name => name), anonymous.OrderBy(name => name));
    }

    [Fact]
    public void Allow_when_read_only_actions_are_a_closed_list()
    {
        var allowed = Controllers()
            .SelectMany(controller => controller
                .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttribute<AllowWhenReadOnlyAttribute>() is not null)
                .Select(method => $"{controller.Name}.{method.Name}"))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Equal(AllowWhenReadOnlyActions.OrderBy(name => name), allowed.OrderBy(name => name));
    }

    /// <summary>
    /// ORG-AC-026..034, TEN-BR-010/014: App catalog controller cho phép Create / Update / SetLock
    /// (quản trị tenant tự quản lý Org và tenant con trong nhánh mình).
    /// D4: không có API xoá — chỉ khoá. Assert: không có DELETE verb.
    /// </summary>
    [Theory]
    [InlineData(typeof(Platform.Orgs.Api.Controllers.AppOrgController))]
    [InlineData(typeof(Platform.Tenants.Api.Controllers.AppTenantController))]
    public void App_catalog_controllers_have_no_delete(Type controller)
    {
        var deleteActions = controller
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>()
                .SelectMany(attribute => attribute.HttpMethods)
                .Any(verb => string.Equals(verb, "DELETE", StringComparison.OrdinalIgnoreCase)))
            .Select(method => method.Name)
            .ToArray();

        Assert.True(typeof(AppApiControllerBase).IsAssignableFrom(controller));
        Assert.Empty(deleteActions);
    }

    /// <summary>Yêu cầu 5 + D1: cơ cấu tổ chức và hồ sơ Org chỉ thuộc App; Platform không có hai chức năng này.</summary>
    [Theory]
    [InlineData(typeof(Platform.OrgStructure.Api.Controllers.OrgStructureController))]
    [InlineData(typeof(Platform.Modules.BusinessProfile.Api.Controllers.BusinessProfileController))]
    public void Org_structure_and_org_profile_belong_to_app(Type controller)
    {
        Assert.True(typeof(AppApiControllerBase).IsAssignableFrom(controller));
        Assert.DoesNotContain("/platform/", RouteOf(controller), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>D6: đọc cấu hình Platform cần <c>Platform.Setting.View</c>, ghi cần <c>Platform.Setting.Manage</c>.</summary>
    [Fact]
    public void Platform_settings_require_view_to_read_and_manage_to_write()
    {
        var controller = typeof(Platform.Modules.Setting.API.Controllers.PlatformSettingController);
        var classPolicies = controller.GetCustomAttributes<AuthorizeAttribute>(inherit: false).Select(item => item.Policy);
        Assert.Contains(Platform.Modules.Setting.Authorization.PlatformSettingPermissions.View, classPolicies);

        var writesWithoutManage = controller
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttributes<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>()
                .SelectMany(attribute => attribute.HttpMethods)
                .Any(verb => !string.Equals(verb, "GET", StringComparison.OrdinalIgnoreCase)))
            .Where(method => !method.GetCustomAttributes<AuthorizeAttribute>()
                .Any(item => item.Policy == Platform.Modules.Setting.Authorization.PlatformSettingPermissions.Manage))
            .Select(method => method.Name)
            .ToArray();
        Assert.Empty(writesWithoutManage);
    }

    /// <summary>D4: đổi khoá dùng quyền "khoá / mở khoá" (<c>*.Delete</c>), không dùng quyền sửa thường.</summary>
    [Theory]
    [InlineData(typeof(Platform.Tenants.Api.Controllers.PlatformTenantController), Platform.Tenants.Authorization.PlatformTenantPermissions.Delete)]
    [InlineData(typeof(Platform.Orgs.Api.Controllers.PlatformOrgController), Platform.Orgs.Authorization.PlatformOrgPermissions.Delete)]
    public void Lock_endpoint_requires_lock_permission(Type controller, string policy)
    {
        var lockAction = controller
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Single(method => method.GetCustomAttributes<HttpPatchAttribute>().Any(item => item.Template == "{id:guid}/lock"));

        Assert.Contains(lockAction.GetCustomAttributes<AuthorizeAttribute>(), item => item.Policy == policy);
    }

    /// <summary>T10: controller App không chạm dữ liệu Master (catalog Tenant/Org chỉ ghi ở site Platform).</summary>
    [Fact]
    public void App_controllers_do_not_depend_on_master_unit_of_work()
    {
        var violations = Controllers()
            .Where(controller => typeof(AppApiControllerBase).IsAssignableFrom(controller))
            .SelectMany(controller => controller.GetConstructors()
                .SelectMany(ctor => ctor.GetParameters())
                .Where(parameter => parameter.ParameterType.Name.Contains("MasterUnitOfWork", StringComparison.Ordinal)
                    || parameter.ParameterType.Name == "ISqlConnectionFactory")
                .Select(parameter => $"{controller.Name}({parameter.ParameterType.Name})"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Realm_controllers_do_not_allow_anonymous_at_class_level()
    {
        var violations = Controllers()
            .Where(controller => RealmBaseOf(controller) is not null
                && controller.GetCustomAttribute<AllowAnonymousAttribute>(inherit: false) is not null)
            .Select(controller => controller.FullName)
            .ToArray();

        Assert.Empty(violations);
    }
}
