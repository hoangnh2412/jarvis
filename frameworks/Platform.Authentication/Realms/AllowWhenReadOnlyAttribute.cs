namespace Platform.Authentication.Realms;

/// <summary>
/// Action ghi vẫn chạy khi request đang chỉ đọc (ADR 2026-11-19 realm-scope-lock D4): đăng xuất, làm mới phiên,
/// đổi mật khẩu, tìm kiếm / xuất / đánh dấu đã đọc dùng phương thức ghi.
/// Danh sách đóng — thêm action phải sửa test <c>RealmControllerArchitectureTests</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AllowWhenReadOnlyAttribute : Attribute
{
}
