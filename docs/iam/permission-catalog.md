---
kind: REF
module: IAM
status: Draft
---

# Danh mục quyền (Permission Catalog) — IAM

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-12-05 | SA | Draft |

**Đây là tài liệu sống** — cập nhật mỗi khi một module thêm/sửa/xoá quyền trong mã nguồn. Nguồn sự thật là code, không phải file này; lệch giữa hai bên thì tin code và mở nợ cập nhật tài liệu.

**Quyền được nạp từ mã nguồn, không tạo được qua giao diện.** Mỗi quyền là một hằng `string` trong một class implement `IPermissionDefinition` (`frameworks/Platform.Permissions.Abstractions/IPermissionDefinition.cs`), gắn `[Display]` cho tên nhóm/mô tả. Catalog build bằng **reflection quét assembly** lúc khởi động (`DefaultPermissionCatalogProvider`, `PermissionCatalog`) — không có bảng "Permissions" để INSERT tay, không có API tạo quyền mới.

## Cách đọc bảng

| Cột | Ý nghĩa |
|---|---|
| **Code** | Hằng chuỗi dùng trong `[Authorize]` / `RoleClaim` (`ClaimType = "Permission"`) |
| **Mô tả** | Nội dung `[Display(Description = ...)]` trên hằng, tiếng Việt, hiển thị trên UI gán quyền |
| **Site** | `Platform` = chỉ dùng ở `/platform/...` (catalog lọc theo `Module == "Platform"`); `App` = dùng ở `/app/...` (catalog loại các code có tiền tố `Platform.`) |
| **Module** | Module code sở hữu class định nghĩa quyền (không phải lúc nào cũng là `IAM` — nhiều module tự khai báo quyền riêng, IAM chỉ gom catalog) |

Quyền **wildcard** `*` và `System.All` (hằng `PermissionCatalog.Wildcard` / `PermissionCatalog.SystemAll`) không nằm trong catalog theo nhóm dưới đây — là full-access đặc biệt, bỏ qua mọi kiểm ABAC (BR-047).

---

## 1. System (`SystemPermissions`)

Site **App** — Module `IdentityAdmin` (`modules/identity/Platform.Modules.IdentityAdmin/Authorization/SystemPermissions.cs`)

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `System.User.Manage` | Quản lý người dùng | App | IdentityAdmin |
| `System.Role.Manage` | Quản lý vai trò | App | IdentityAdmin |
| `System.Company.View` | Xem thông tin doanh nghiệp | App | IdentityAdmin |
| `System.Company.Manage` | Quản lý thông tin doanh nghiệp | App | IdentityAdmin |
| `System.Unit.View` | Xem đơn vị | App | IdentityAdmin |
| `System.Unit.Manage` | Quản lý đơn vị | App | IdentityAdmin |
| `Org.View` | Xem phạm vi tổ chức (catalog Org) | App | IdentityAdmin |
| `Org.Manage` | Quản lý phạm vi tổ chức (catalog Org) | App | IdentityAdmin |
| `System.Email.View` | Xem cấu hình email SMTP | App | IdentityAdmin |
| `System.Email.Manage` | Cập nhật cấu hình email SMTP | App | IdentityAdmin |

## 2. Platform Shell (`PlatformShellPermissions`)

Site **Platform** — Module `IdentityAdmin`

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.Shell.Access` | Vào ứng dụng | Platform | IdentityAdmin |

## 3. Platform — Người dùng nền tảng (`PlatformUserPermissions`)

Site **Platform** — Module `IdentityAdmin`

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.User.Manage` | Mở menu người dùng nền tảng | Platform | IdentityAdmin |
| `Platform.User.View` | Xem người dùng nền tảng | Platform | IdentityAdmin |
| `Platform.User.Create` | Tạo người dùng nền tảng | Platform | IdentityAdmin |
| `Platform.User.Update` | Sửa người dùng nền tảng | Platform | IdentityAdmin |
| `Platform.User.Delete` | Xóa người dùng nền tảng | Platform | IdentityAdmin |

## 4. Platform — Vai trò nền tảng (`PlatformRolePermissions`)

Site **Platform** — Module `IdentityAdmin`

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.Role.Manage` | Mở menu vai trò nền tảng | Platform | IdentityAdmin |
| `Platform.Role.View` | Xem vai trò nền tảng | Platform | IdentityAdmin |
| `Platform.Role.Create` | Tạo vai trò nền tảng | Platform | IdentityAdmin |
| `Platform.Role.Update` | Sửa vai trò nền tảng | Platform | IdentityAdmin |
| `Platform.Role.Delete` | Xóa vai trò nền tảng | Platform | IdentityAdmin |

## 5. Platform — Org (`PlatformOrgPermissions`)

Site **Platform** — Module `Orgs` (`modules/orgs/Platform.Orgs/Authorization/PlatformOrgPermissions.cs`)

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.Org.Manage` | Mở menu quản trị org | Platform | Orgs |
| `Platform.Org.View` | Xem catalog org | Platform | Orgs |
| `Platform.Org.Create` | Tạo org | Platform | Orgs |
| `Platform.Org.Update` | Sửa org | Platform | Orgs |
| `Platform.Org.Delete` | Khoá / mở khoá organization (lan xuống org con) | Platform | Orgs |

## 6. Platform — Tenant (`PlatformTenantPermissions`)

Site **Platform** — Module `Tenants` (`modules/tenants/Platform.Tenants/Authorization/PlatformTenantPermissions.cs`)

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.Tenant.Manage` | Mở menu quản trị tenant | Platform | Tenants |
| `Platform.Tenant.View` | Xem catalog tenant | Platform | Tenants |
| `Platform.Tenant.Create` | Tạo tenant | Platform | Tenants |
| `Platform.Tenant.Update` | Sửa tenant | Platform | Tenants |
| `Platform.Tenant.Delete` | Khoá / mở khoá tenant (lan xuống tenant con và org) | Platform | Tenants |
| `Platform.Tenant.Connection` | Ghi connection tenant (một lần) | Platform | Tenants |

## 7. Platform — Phạm vi truy cập (`PlatformPolicyScopePermissions`)

Site **Platform** — Module `IdentityAdmin`

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.PolicyScope.Manage` | Mở menu phạm vi truy cập | Platform | IdentityAdmin |
| `Platform.PolicyScope.View` | Xem phạm vi truy cập | Platform | IdentityAdmin |
| `Platform.PolicyScope.Create` | Tạo phạm vi truy cập | Platform | IdentityAdmin |
| `Platform.PolicyScope.Update` | Sửa phạm vi truy cập | Platform | IdentityAdmin |
| `Platform.PolicyScope.Delete` | Xóa phạm vi truy cập | Platform | IdentityAdmin |

## 8. Platform — Setting (`PlatformSettingPermissions`)

Site **Platform** — Module `Setting` (`modules/settings/Platform.Modules.Setting/Authorization/PlatformSettingPermissions.cs`) — ADR [`2026-11-19_platform_realm-scope-lock.md`](../_shared/adr/2026-11-19_platform_realm-scope-lock.md) D6

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Platform.Setting.View` | Xem cấu hình Platform | Platform | Setting |
| `Platform.Setting.Manage` | Sửa cấu hình Platform | Platform | Setting |

## 9. Tenant — Setting (`TenantSettingPermissions`)

Site **App** — Module `Setting` (`modules/settings/Platform.Modules.Setting/Authorization/TenantSettingPermissions.cs`) — quyền riêng tenant (`/settings`), SET-BR-016

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Tenant.Setting.View` | Xem cấu hình Tenant | App | Setting |
| `Tenant.Setting.Manage` | Sửa cấu hình Tenant | App | Setting |

## 10. Org — Setting (`OrgSettingPermissions`)

Site **App** — Module `Setting` (`modules/settings/Platform.Modules.Setting/Authorization/OrgSettingPermissions.cs`) — quyền riêng Org (`/org/settings`), SET-BR-016. Kiểm quyền **bao trùm**: `Tenant.Setting.Manage` cũng cho phép sửa setting của Org (admin tenant không cần phân quyền riêng từng Org) — xem `OrgSettingController.HasOrgSettingAccess`.

| Code | Mô tả | Site | Module |
|---|---|---|---|
| `Org.Setting.View` | Xem cấu hình Org | App | Setting |
| `Org.Setting.Manage` | Sửa cấu hình Org | App | Setting |

---

## Ghi chú

- Catalog UI gán quyền cho **vai trò Platform** chỉ lấy các quyền có `Module == "Platform"` (`PermissionCatalog.ForPlatformRoleCatalog`); catalog cho **vai trò App** lấy phần còn lại, loại bỏ mọi code tiền tố `Platform.` (`PermissionCatalog.ForAppRoleCatalog`).
- `System.All` và `*` là full-access đặc biệt — không liệt kê như quyền thường, chỉ `Admin` toàn hệ thống nên có (BR-047); `TenantAdmin`/`OrgAdmin` luôn kèm policy `SameTenant`/`SameOrg` tương ứng, không dùng wildcard trần.
- Thêm quyền mới = thêm hằng `[Display]` vào class `IPermissionDefinition` hiện có, hoặc tạo class mới trong module tương ứng — không sửa file này tay để "tạo" quyền; chỉ đồng bộ lại khi code đã đổi.
- Trace: `docs/iam/iam-roles/fr.md` (IAM-FR-033 "Xem danh mục quyền"), ADR [`2026-08-14_platform_rbac-abac-authorization.md`](../_shared/adr/2026-08-14_platform_rbac-abac-authorization.md) D19/V4 (whitelist catalog permission — chưa 🔴 chốt cứng).

---

## Change Log

| Version | Thay đổi | Tác giả |
|---------|----------|---------|
| — | Khởi tạo — 10 class quyền hiện có trong code (2026-12-05) | SA |
