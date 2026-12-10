namespace Platform.Modules.IdentityAdmin.Abstractions;

public sealed record IdentityInstallRequest(
    string UserName,
    string Password,
    string? DisplayName);

public interface ISystemInstallService
{
    /// <summary>
    /// Cài đặt hệ thống: tạo user root nền tảng, trả id user. Thiếu tên / mật khẩu ⇒ <c>BadRequestException</c>;
    /// đã cài ⇒ <c>ConflictException</c>; mật khẩu không đạt chính sách ⇒ <c>BadRequestException</c> kèm danh sách lỗi ở <c>Content</c>.
    /// </summary>
    Task<Guid> InstallAsync(
        IdentityInstallRequest request,
        CancellationToken cancellationToken = default);
}
