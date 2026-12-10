# 08 — Role Template: API trả mẫu cho FE (không seed DB)

## Mô tả

Hiện thực IAM-BR-037: khi tạo vai trò nghiệp vụ, hệ thống gợi ý danh sách mẫu tham chiếu.
Dữ liệu tĩnh (hằng trong code), không lưu DB, không seed, không migration.

## Thay đổi

| File | Loại | Mô tả |
|------|------|-------|
| `modules/identity/Platform.Modules.IdentityAdmin/Authorization/RoleTemplateDefinitions.cs` | NEW | Hằng 8 mẫu vai trò (`RoleTemplateDefinitions.All`) + `RoleTemplateDto` |
| `modules/identity/Platform.Modules.IdentityAdmin.Api/Controllers/AppIdentityRolesController.cs` | MODIFIED | Thêm `GET /app/roles/templates` |
| `modules/identity/Platform.Modules.IdentityAdmin.Api/Controllers/PlatformRolesController.cs` | MODIFIED | Thêm `GET /platform/roles/templates` |
| `UnitTest/IdentityAdmin/RoleTemplateTests.cs` | NEW | 7 unit test |

## Endpoints

- `GET /api/v1/app/roles/templates` — danh sách mẫu cho App (AllowAnonymous — chỉ đọc dữ liệu tham khảo)
- `GET /api/v1/platform/roles/templates` — danh sách mẫu cho Platform

Response: `[{ name, displayName, roleLevel, permissions: [...], policies: [...] }]`

## Template mapping (hrm-danh-muc-mau-viet-nam.md)

| Chức danh | Name | RoleLevel |
|-----------|------|-----------|
| Chủ tịch / CEO | chairman | 700 |
| Phó Tổng Giám đốc | vice-president | 650 |
| Giám đốc | director | 600 |
| Kế toán trưởng | chief-accountant | 600 |
| Trưởng phòng | department-manager | 500 |
| Phó phòng | deputy-department-manager | 450 |
| Trưởng nhóm | team-leader | 400 |
| Nhân viên | employee | 100 |

Mapping gốc từ Position level (HRM data): Chủ tịch/CEO → cấp 1, Trưởng phòng → cấp 3,
Trưởng nhóm → cấp 4 — chuyển đổi tương đối sang thang RoleLevel của Platform (100–1000,
giữ dưới mức OrgAdmin=800 vì đây là business role).

## Bằng chứng

### Build

```
dotnet build --nologo -v q
Build succeeded.
    0 Error(s)
```

### Test

```
dotnet test --filter "FullyQualifiedName~RoleTemplate"
Passed!  - Failed: 0, Passed: 7, Total: 7
  - Templates_list_is_not_empty
  - Each_template_has_required_fields
  - Template_names_are_unique
  - Known_templates_have_expected_role_level (4 theory cases)
  - Employee_template_has_minimal_permissions
  - Chairman_template_has_management_permissions
  - Role_levels_are_ordered_descending
```

Gộp cùng step 07 trong lần chạy cuối: 319/319 pass toàn bộ suite liên quan.

| # | Tiêu chí | Kết quả |
|---|----------|---------|
| 1 | File constant/JSON chứa mẫu vai trò (từ HRM data) | ✅ `RoleTemplateDefinitions.All`, 8 mẫu |
| 2 | API endpoint trả danh sách mẫu | ✅ `GET /app/roles/templates`, `GET /platform/roles/templates` |
| 3 | Không lưu DB, không migration | ✅ `static readonly` list, không `DbSet`, không `EF migration` |
| 4 | Unit test | ✅ 7 test, bao phủ: không rỗng, đủ trường, tên duy nhất, level đúng mapping, thứ tự giảm dần |
