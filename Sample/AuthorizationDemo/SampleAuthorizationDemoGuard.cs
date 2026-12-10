using Platform.DDD.Domain.Shared.ExceptionHandling;
using Sample.ErrorCodes;

namespace Sample.AuthorizationDemo;

/// <summary>
/// Kiểm đầu vào của demo phân quyền (AuthorizationDemo, ExpenseSample) — ném lỗi có mã để controller không tự trả
/// <c>BadRequest</c> / <c>Problem</c>.
/// </summary>
public static class SampleAuthorizationDemoGuard
{
    /// <summary>
    /// Không có user demo ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.DemoUserNotFound"/>,
    /// danh sách user demo đi ở <c>data</c>.
    /// </summary>
    public static SampleAuthorizationDemoData.DemoUser RequireUser(string? userName) =>
        SampleAuthorizationDemoData.FindUser(userName ?? string.Empty)
        ?? throw new BadRequestException(SampleErrorCode.DemoUserNotFound, new ErrorMessageArgs(userName))
        {
            Content = SampleAuthorizationDemoData.Users.Select(u => u.UserName).ToArray(),
        };

    /// <summary>Tenant / Department không có ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.DemoScopeInvalid"/>, danh mục hợp lệ ở <c>data</c>.</summary>
    public static void RequireScope(string tenant, string department)
    {
        var validScope = SampleAuthorizationDemoData.Tenants.ContainsKey(tenant)
            && SampleAuthorizationDemoData.Departments.ContainsKey(department);
        if (!validScope)
        {
            throw new BadRequestException(SampleErrorCode.DemoScopeInvalid)
            {
                Content = new
                {
                    Tenants = SampleAuthorizationDemoData.Tenants.Keys,
                    Departments = SampleAuthorizationDemoData.Departments.Keys,
                },
            };
        }
    }

    /// <summary>Header <paramref name="headerName"/> không phải user demo ⇒ <see cref="UnauthorizedException"/> <see cref="SampleErrorCode.DemoUserHeaderInvalid"/>.</summary>
    public static Guid RequireHeaderUserId(string headerName, string? headerValue) =>
        SampleAuthorizationDemoData.FindUser(headerValue ?? string.Empty)?.Id
        ?? throw new UnauthorizedException(
            SampleErrorCode.DemoUserHeaderInvalid,
            new ErrorMessageArgs(headerName, string.Join(", ", SampleAuthorizationDemoData.Users.Select(u => u.UserName))));

    /// <summary>Không có quyền ⇒ <see cref="ForbiddenException"/> <see cref="SampleErrorCode.PermissionMissing"/>.</summary>
    public static void RequirePermission(bool granted, string permission)
    {
        if (!granted)
            throw new ForbiddenException(SampleErrorCode.PermissionMissing, new ErrorMessageArgs(permission));
    }

    /// <summary>Department không có ⇒ <see cref="BadRequestException"/> <see cref="SampleErrorCode.DepartmentNotFound"/>; trả id phòng ban.</summary>
    public static Guid RequireDepartment(string department) =>
        SampleAuthorizationDemoData.Departments.TryGetValue(department, out var departmentId)
            ? departmentId
            : throw new BadRequestException(SampleErrorCode.DepartmentNotFound, new ErrorMessageArgs(department));

    /// <summary>Policy từ chối ⇒ <see cref="ForbiddenException"/> <see cref="SampleErrorCode.PolicyDenied"/> với lý do của engine.</summary>
    public static void RequireAllowed(bool isAllowed, string? reason)
    {
        if (!isAllowed)
            throw new ForbiddenException(SampleErrorCode.PolicyDenied, new ErrorMessageArgs(reason));
    }
}
