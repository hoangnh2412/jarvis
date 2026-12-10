using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;

namespace Platform.Modules.IdentityAdmin.Abstractions;

public sealed record UserOrgScopeResultDto(
    Guid Id,
    Guid? OrganizationalUnitId,
    string? UnitType,
    string? BusinessProfileId,
    string? Path);

public interface IUserOrgScopeAdminService
{
    /// <summary>Thiếu phạm vi ⇒ <c>ForbiddenException</c>; user / đơn vị không có ⇒ <c>NotFoundException</c>.</summary>
    Task<UserOrgScopeResultDto> SetUserScopeAsync(
        Guid userId,
        Guid? organizationalUnitId,
        CancellationToken cancellationToken = default);
}

public static class UserOrgScopeAdmin
{
    /// <summary>Host chưa đăng ký <see cref="IUserOrgScopeAdminService"/> (module Account) ⇒ <c>NotFoundException</c> 99404.</summary>
    public static IUserOrgScopeAdminService Require(IUserOrgScopeAdminService? service) =>
        service ?? throw new NotFoundException(BaseErrorCode.NotFound);
}
