# 01-audit — Rà soát code vs docs IAM

## Phương pháp

Đọc từng handler/controller qua CodeGraph, đối chiếu từng BR/FR. Ghi finding theo format: confirmed / đã fix / false positive.

## Bảng finding

### iam-auth — Đăng nhập & phiên

| # | BR/FR | File | Finding | Mức |
|---|-------|------|---------|-----|
| F01 | BR-010 (lockout) FR-001 | `PlatformLoginCommandHandler.cs:27-37` | ✅ **Đã fix** — gọi `AccessFailedAsync` khi sai (dòng 30), `ResetAccessFailedCountAsync` khi đúng (dòng 37). Dùng đúng `UserManager` | — |
| F02 | BR-010 (lockout) FR-002 | `AppLoginCommandHandler.cs:59-78` | ⚠️ **Confirmed** — tăng `AccessFailedCount` thủ công (`+= 1`, dòng 60) thay vì `AccessFailedAsync`. **Hệ quả**: không tự kích lockout khi vượt `MaxFailedAccessAttempts` (chỉ bắt lockout đặt tay). Reset count (dòng 74) cũng thủ công | Trung bình |
| F03 | BR-011 (refresh 2 site) FR-001 | `PlatformLoginCommandHandler.cs:46` | ❌ **Confirmed** — `RefreshToken = string.Empty`. Docs chốt cả 2 site đều có refresh token | Cao |
| F04 | BR-021 (phiên chứa iss/aud) | `AccountAccessTokenIssuer.cs:52-55` | ✅ **Đã fix** — code đọc `iss` từ `ValidIssuers`, `aud` từ `Audience/ValidAudiences`. Cần verify config có giá trị | Thấp |
| F05 | BR-012 (thu hồi phiên) FR-003/010/011 | — | ❌ **Chưa có** — không có bảng `UserSessions`, không có `IRevokedTokenCache`. Logout chỉ xoá cookie client | Cao |
| F06 | BR-013/014/015 (xem/force/giới hạn phiên) FR-010..013 | — | ❌ **Chưa có** — không có API session management | Cao |
| F07 | BR-016/017/018 (mật khẩu định kỳ + tái dùng) FR-006/007 | — | ❌ **Chưa có** — không có `PasswordChangedAt`, không có `PasswordHistories`. Framework có `PasswordExpirationOptions` nhưng chưa enforce | Trung bình (hoãn theo kế hoạch) |
| F08 | BR-005/006/007 (chuyển ngữ cảnh) FR-005 | `OrgFirstRequestScopeResolver` | ⚠️ **Thiếu** — scope resolver cho đổi tenant/org nhưng **không kiểm 2 permission** `Tenant.SwitchChild` / `Tenant.AccessChildOrg`. Mọi user tenant cha vào được mọi tenant con | Cao |

### iam-users — Quản lý người dùng

| # | BR/FR | File | Finding | Mức |
|---|-------|------|---------|-----|
| F09 | BR-022 (Admin mở tenant/org trước) FR-016..021 | `GetUsersQueryHandler.cs:36-39` | ✅ **Đã fix** — lọc theo `TenantId`/`OrgId` của actor. Admin (TenantId=null) thấy mọi user | — |
| F10 | BR-022..024 (scope) FR-016 | `CreateUserCommandHandler.cs` | ⚠️ **Cần verify** — code bị cắt. Cần đọc hết `HandleAsync` để xác nhận có `IsWithinActorScopeAsync` | Trung bình |
| F11 | BR-028 (governance) FR-019..021 | `UpdateUserCommandHandler.cs:36-39` `DeleteUserCommandHandler.cs:39-43` | ✅ **Đã fix** — cả Update/Delete đều gọi `CanManageUserAsync` + `IsWithinActorScopeAsync` | — |
| F12 | BR-029 (CRUD) FR-017 | `GetUsersQueryHandler.cs:53` | ⚠️ **N+1 query** — `GetRolesAsync` gọi từng user trong loop. Chưa phải bug nghiệp vụ nhưng ảnh hưởng performance | Thấp |
| F13 | BR-027 (soft delete) FR-021 | `DeleteUserCommandHandler.cs:45` | ❌ **Confirmed** — gọi `_userManager.DeleteAsync(user)` = **hard delete** (Identity mặc định). BR-027 yêu cầu soft delete (vô hiệu hoá) | Cao |

### iam-roles — Vai trò & quyền

| # | BR/FR | File | Finding | Mức |
|---|-------|------|---------|-----|
| F14 | BR-032 (role thuộc tenant/org) FR-024 | `CreateRoleCommandHandler.cs:37-44` | ❌ **Confirmed** — tạo role không gán `TenantId`/`OrgId`. Entity `Role` không có cột `TenantId`/`OrgId`. Role hiện là **global**, lệch BR-032 (role thuộc riêng tenant/org) | Cao |
| F15 | BR-031 (system role bất biến) FR-027/028 | `UpdateRoleCommandHandler.cs` `DeleteRoleCommandHandler.cs:39` | ✅ **Đã fix** — cả Update/Delete đều kiểm `IsSystemRole` → reject | — |
| F16 | BR-033 (governance level) FR-024..028 | `CreateRoleCommandHandler.cs:34` `DeleteRoleCommandHandler.cs:42` | ✅ **Đã fix** — kiểm `CanCreateRoleWithLevelAsync` / `CanManageRoleAsync` | — |
| F17 | BR-038 (grant scope — gán) FR-029 | `AssignPermissionToRoleCommandHandler.cs` | ⚠️ **Partial** — kiểm actor có permission (C6). Nhưng kiểm **tập hợp gộp** từ mọi role, không kiểm **per-role-path** (ADR V10) | Trung bình |
| F18 | BR-038 (grant scope — gỡ policy) FR-032 | `RemovePolicyFromRoleCommandHandler.cs` | ⚠️ **Partial** — doc comment nói kiểm V8 nhưng code bị cắt. Cần đọc hết logic | Trung bình |
| F19 | BR-034/039 (permission check) | Mọi handler IdentityAdmin | ❌ **Confirmed** — không handler nào kiểm permission (`System.User.Manage`, `System.Role.Manage`). Chỉ kiểm RoleLevel. Director (700) gọi được CRUD user/role nếu tới được endpoint | Cao |
| F20 | BR-030/031/047 (system role đặc biệt) DEC-ARC-007 | `AuthorizationEngine` | ❌ **Chưa có** — engine chưa có nhánh `if IsSystemRole → auto pass RBAC + ABAC cố định`. Hiện gán permission/policy qua RoleClaim cho TenantAdmin/OrgAdmin | Cao |
| F21 | BR-037 (bộ mẫu vai trò) FR-024 | — | ❌ **Chưa có** — không có API trả role template | Thấp |

### iam-data-scope — Phạm vi dữ liệu

| # | BR/FR | File | Finding | Mức |
|---|-------|------|---------|-----|
| F22 | BR-040 (RBAC AND ABAC) FR-039 | `AuthorizationEngine` | ✅ **Đã có** — engine evaluate RBAC → ABAC, fail-fast RBAC | — |
| F23 | BR-041 (AND/OR 3 tầng) | `AuthorizationEngine`, `DataScopeFilter` | ✅ **Đã có** — per-role-path (Q8), OR rule, AND policy | — |
| F24 | BR-042/043 (operand/operator whitelist) | `OperandValidator.cs`, `IOperandRegistry` | ✅ **Đã có** — whitelist + validate khi lưu + reject khi evaluate | — |
| F25 | BR-046 (auto-stamp TenantId/OrgId/CreatedBy) FR-037 | — | ⚠️ **Nằm ở module nghiệp vụ** — IAM không có interceptor chung. Mỗi module tự stamp. Không phải bug IAM nhưng thiếu cơ chế chung | Thấp |

## Tóm tắt

| Mức | Số lượng | Chi tiết |
|-----|---------|---------|
| ❌ Confirmed (phải sửa) | **8** | F03, F05, F06, F13, F14, F19, F20 + F08 |
| ⚠️ Partial / cần sửa | **5** | F02, F10, F12, F17, F18 |
| ✅ Đã fix / false positive | **9** | F01, F04, F09, F11, F15, F16, F22, F23, F24 |
| ❌ Chưa có (tính năng mới) | **4** | F05, F06, F07, F21 |

## Finding nghiêm trọng nhất (sửa trước)

| Ưu tiên | Finding | Vấn đề |
|---------|---------|--------|
| **P0** | F13 | `DeleteAsync` = hard delete, BR yêu cầu soft delete |
| **P0** | F14 | Role không có TenantId/OrgId → global thay vì per-tenant/org |
| **P0** | F20 | Engine chưa có system role auto-pass (DEC-ARC-007) |
| **P1** | F03 | Platform không có refresh token |
| **P1** | F19 | Handler không kiểm permission |
| **P1** | F08 | Context switch không kiểm quyền |
| **P2** | F02 | App login dùng AccessFailedCount thủ công |
| **P2** | F17/F18 | Grant-scope kiểm tập hợp, không per-path |

## Bằng chứng

- Đọc code qua CodeGraph: `PlatformLoginCommandHandler`, `AppLoginCommandHandler`, `AccountAccessTokenIssuer`, `CreateUserCommandHandler`, `GetUsersQueryHandler`, `UpdateUserCommandHandler`, `DeleteUserCommandHandler`, `CreateRoleCommandHandler`, `UpdateRoleCommandHandler`, `DeleteRoleCommandHandler`, `AssignPermissionToRoleCommandHandler`, `AssignPolicyToRoleCommandHandler`, `RemovePolicyFromRoleCommandHandler`, `AuthorizationSeeder`, `SystemAuthorizationAligner`, `OperandValidator`
- Đối chiếu: 50 BR (iam-auth 19, iam-users 10, iam-roles 10, iam-data-scope 11), 41 FR, SAD §7
- Entity `Role` không có `TenantId`/`OrgId` → xác nhận qua codegraph `Role.cs` (chỉ có `RoleLevel`, `IsSystemRole`, `DisplayName`, `CreatedAt`)
