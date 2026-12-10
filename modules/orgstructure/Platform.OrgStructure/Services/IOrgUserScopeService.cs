namespace Platform.OrgStructure.Services;

/// <summary>Đồng bộ claim đơn vị / vị trí của user theo cơ cấu tổ chức.</summary>
public interface IOrgUserScopeService
{
    /// <summary>
    /// Gán đơn vị <paramref name="organizationalUnitId"/> (null hoặc rỗng ⇒ bỏ gán) vào claim của user trong tổ chức.
    /// User không có ⇒ <c>NotFoundException</c> <see cref="OrgStructureErrorCode.UserNotFound"/>;
    /// đơn vị không thuộc tổ chức ⇒ <see cref="OrgStructureErrorCode.UnitNotFound"/>.
    /// </summary>
    Task<OrgUserScopeResult> SetUserScopeAsync(
        Guid orgId,
        Guid userId,
        Guid? organizationalUnitId,
        CancellationToken cancellationToken = default);

    /// <summary>Đồng bộ claim sau khi thêm / sửa thành viên đơn vị. User hoặc đơn vị không còn ⇒ bỏ qua.</summary>
    Task SyncMemberClaimsAsync(
        Guid orgId,
        Guid userId,
        Guid organizationalUnitId,
        Guid jobPositionId,
        CancellationToken cancellationToken = default);
}

public sealed record OrgUserScopeResult(
    Guid Id,
    Guid? OrganizationalUnitId,
    string? UnitType,
    string? BusinessProfileId,
    string? Path);
