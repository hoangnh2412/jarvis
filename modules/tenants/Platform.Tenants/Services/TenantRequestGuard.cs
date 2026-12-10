using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Tenants.Models;

namespace Platform.Tenants.Services;

/// <summary>Kiểm kết quả tra cứu / đầu vào API tenant — ném lỗi có mã để controller không tự xử lý lỗi.</summary>
public static class TenantRequestGuard
{
    /// <summary>Không tìm thấy ⇒ <see cref="NotFoundException"/> <see cref="TenantErrorCode.NotFound"/>.</summary>
    public static TenantDescriptor RequireFound(TenantDescriptor? tenant) =>
        tenant ?? throw new NotFoundException(TenantErrorCode.NotFound);

    /// <summary>Thiếu admin khởi tạo ⇒ <see cref="BadRequestException"/> <see cref="TenantErrorCode.InitialAdminRequired"/>.</summary>
    public static T RequireInitialAdmin<T>(T? initialAdmin)
        where T : class =>
        initialAdmin ?? throw new BadRequestException(TenantErrorCode.InitialAdminRequired);

    /// <summary>Thiếu mức khoá ⇒ <see cref="BadRequestException"/> <see cref="BaseErrorCode.BadRequest"/> (99400).</summary>
    public static CatalogLockLevel RequireLockLevel(CatalogLockLevel? level) =>
        level is CatalogLockLevel value && CatalogLock.IsDefined(value)
            ? value
            : throw new BadRequestException(BaseErrorCode.BadRequest);
}
