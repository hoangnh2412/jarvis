# IAM — Module Tài khoản & phân quyền

Module quản lý đăng nhập, phiên làm việc, người dùng, vai trò & quyền (RBAC), và phạm vi dữ liệu (ABAC) cho cả hai site (Platform và App/Tenant).

## Feature folders

| Folder | Mô tả | BR | UC | FR | AC |
|---|---|---|---|---|---|
| `iam-auth/` | Đăng nhập & phiên: login 2 site, logout, refresh, session lock, login catalog, đổi/quên mật khẩu, hồ sơ cá nhân | BR-001..019 | UC-001..010 | FR-001..015 | AC-001..043 |
| `iam-users/` | Quản lý người dùng: cấp Tenant (không gắn org) hoặc cấp Org (đúng 1 org); Admin điều hướng vào tenant/org, TenantAdmin mở rộng sang tenant con cần quyền, OrgAdmin giới hạn trong org mình; nhiều vai trò/người dùng; provisioning admin khi tạo tenant/org; role governance | BR-020..029 | UC-011..016 | FR-016..023 | AC-044..057 |
| `iam-roles/` | Vai trò & quyền (RBAC): CRUD role 2 site, System Role bất biến (Admin bỏ qua ABAC, TenantAdmin/OrgAdmin vẫn qua ABAC), Business Role gắn 1 tenant/org, bộ mẫu vai trò gợi ý, gán permission/policy trong giới hạn của actor, chặn bỏ policy nới rộng phạm vi, permission catalog, role governance | BR-030..039 | UC-017..025 | FR-024..034 | AC-058..078 |
| `iam-data-scope/` | Phạm vi dữ liệu (ABAC): chỉ gán chính sách chuẩn (seed, không tự tạo qua UI), operand/operator whitelist (có `StartsWith`), 7 policy chuẩn (SameTenant/SameOrg/SameOrganizationalUnit/SameLegalEntity/WithinOuSubtree/OwnerOnly/ApproveLimit), công thức RBAC AND ABAC, auto-stamp TenantId/OrgId/CreatedBy, chặn đổi phạm vi sang tenant/org khác | BR-040..050 | UC-026..030 | FR-035..041 | AC-079..091 |

## File convention

Mỗi feature folder chứa:

| File | Nội dung | Vai viết |
|---|---|---|
| `br.md` | Business Rules — luật nghiệp vụ | BA |
| `uc.md` | Use Cases — luồng sử dụng | BA |
| `fr.md` | Functional Requirements — yêu cầu chức năng | BA |
| `ac.md` | Acceptance Criteria (Gherkin) — tiêu chí nghiệm thu | BA |

Chưa có: `tc.md` (QC viết sau khi AC ổn), `nfr.md` (SA viết riêng).

Module-level docs (đặt tại `docs/iam/`):

| File | Nội dung | Vai viết |
|---|---|---|
| `sad.md` | Solution Architecture Document — ERD, component, luồng chính, cross-cutting | SA |
| `api.md` | API Specification — danh mục endpoint, chi tiết request/response/error | SA |

## Nguồn gốc

Khai quật (as-built) từ code đang chạy:

- `modules/identity/Platform.Modules.Account` — đăng nhập, phiên, hồ sơ cá nhân
- `modules/identity/Platform.Modules.Account.Api` — API controller cho account
- `modules/identity/Platform.Modules.IdentityAdmin` — CRUD user/role, permission, policy
- `modules/identity/Platform.Modules.IdentityAdmin.Api` — API controller cho admin
- `frameworks/Platform.Authorization` — operand registry, role governance, permission provider
- `frameworks/Platform.Authentication.Identity` — entity User, Role (ASP.NET Identity)

Tài liệu thiết kế tham chiếu:

- ADR `docs/_shared/adr/identity-requirement.md` — thiết kế RBAC + ABAC chi tiết
- ADR `docs/_shared/adr/2026-11-19_platform_realm-scope-lock.md` — realm, scope, session lock
- Dev guide `docs/_shared/guide/dev-guide/authentication/`

## Việc còn mở chung

| # | Mô tả | Trace |
|---|---|---|
| 1 | Đổi ngữ cảnh tenant con / Org tenant con — logic và quyền chi tiết viết ở `iam-auth` khi đầy đủ | doc-debt #8, DEC-REQ-005 |
| 2 | ADR `realm-scope-lock` D2 mâu thuẫn DEC #18 (chọn Org không bắt buộc ở site App) — cần ADR mới/bổ sung | doc-debt #9 |
| 3 | Code chưa kiểm 2 quyền mới "chuyển tenant con" / "truy cập Org tenant con" | doc-debt #10 |
| 4 | OST + ABAC cho site Platform — code chỉ có cho App | doc-debt #4 |
| 5 | TC (test case) chưa viết — chờ AC ổn định | — |
| 6 | NFR chưa viết — chờ SA thiết kế chi tiết | — |
