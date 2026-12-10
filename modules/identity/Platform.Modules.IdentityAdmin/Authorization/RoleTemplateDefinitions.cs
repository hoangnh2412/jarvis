namespace Platform.Modules.IdentityAdmin.Authorization;

/// <summary>
/// Danh sách mẫu vai trò tham chiếu (IAM-BR-037). FE hiển thị khi tạo vai trò nghiệp vụ,
/// người chọn một mẫu làm điểm xuất phát rồi tuỳ chỉnh. Không lưu DB, không seed.
/// Mapping từ <c>hrm-danh-muc-mau-viet-nam.md</c>: Chức danh → RoleLevel.
/// </summary>
public static class RoleTemplateDefinitions
{
    public static IReadOnlyList<RoleTemplateDto> All { get; } = BuildTemplates();

    private static List<RoleTemplateDto> BuildTemplates() =>
    [
        new(
            Name: "chairman",
            DisplayName: "Chủ tịch / CEO",
            RoleLevel: 700,
            Permissions: ["System.User.Manage", "System.Role.Manage", "System.Company.Manage", "System.Company.View", "System.Unit.Manage", "System.Unit.View", "Org.View", "Org.Manage"],
            Policies: []),

        new(
            Name: "vice-president",
            DisplayName: "Phó Tổng Giám đốc",
            RoleLevel: 650,
            Permissions: ["System.User.Manage", "System.Role.Manage", "System.Company.View", "System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "director",
            DisplayName: "Giám đốc",
            RoleLevel: 600,
            Permissions: ["System.User.Manage", "System.Company.View", "System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "chief-accountant",
            DisplayName: "Kế toán trưởng",
            RoleLevel: 600,
            Permissions: ["System.Company.View", "System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "department-manager",
            DisplayName: "Trưởng phòng",
            RoleLevel: 500,
            Permissions: ["System.User.Manage", "System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "deputy-department-manager",
            DisplayName: "Phó phòng",
            RoleLevel: 450,
            Permissions: ["System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "team-leader",
            DisplayName: "Trưởng nhóm",
            RoleLevel: 400,
            Permissions: ["System.Unit.View", "Org.View"],
            Policies: []),

        new(
            Name: "employee",
            DisplayName: "Nhân viên",
            RoleLevel: 100,
            Permissions: ["Org.View"],
            Policies: []),
    ];
}

/// <summary>Mẫu vai trò tham chiếu — chỉ dữ liệu tĩnh, không có ID hay liên kết DB.</summary>
public sealed record RoleTemplateDto(
    string Name,
    string DisplayName,
    int RoleLevel,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Policies);
