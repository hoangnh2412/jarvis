using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Abstractions;

namespace Platform.Orgs.Services;

/// <summary>Kiểm kết quả tra cứu / đầu vào API org — ném lỗi có mã để controller không tự xử lý lỗi.</summary>
public static class OrgRequestGuard
{
    /// <summary>Không tìm thấy ⇒ <see cref="NotFoundException"/> <see cref="OrgErrorCode.NotFound"/>.</summary>
    public static OrgDescriptor RequireFound(OrgDescriptor? org) =>
        org ?? throw new NotFoundException(OrgErrorCode.NotFound);

    /// <summary>Thiếu admin khởi tạo ⇒ <see cref="BadRequestException"/> <see cref="OrgErrorCode.InitialAdminRequired"/>.</summary>
    public static T RequireInitialAdmin<T>(T? initialAdmin)
        where T : class =>
        initialAdmin ?? throw new BadRequestException(OrgErrorCode.InitialAdminRequired);

    /// <summary>Thiếu mức khoá ⇒ <see cref="BadRequestException"/> <see cref="BaseErrorCode.BadRequest"/> (99400).</summary>
    public static CatalogLockLevel RequireLockLevel(CatalogLockLevel? level) =>
        level is CatalogLockLevel value && CatalogLock.IsDefined(value)
            ? value
            : throw new BadRequestException(BaseErrorCode.BadRequest);
}
