---
kind: SAD
module: IAM
status: Draft
---

# SAD — IAM (Tài khoản & phân quyền)

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-12-05 | SA | Draft |

## 1. Context

### 1.1 Phạm vi module

IAM quản lý **đăng nhập, phiên làm việc, người dùng, vai trò & quyền (RBAC) và phạm vi dữ liệu (ABAC)** cho cả hai site — **Platform** (đội vận hành nền tảng, không gắn tenant/org) và **Tenant/App** (2 vùng: tenant admin zone + org work zone). 4 feature folder (`docs/iam/{feature}/`):

| Feature | Nội dung | BR | UC | FR | AC |
|---|---|---|---|---|---|
| `iam-auth` | Login 2 site, logout, refresh, session, login catalog, đổi/quên mật khẩu, hồ sơ cá nhân | BR-001..018 | UC-001..010 | FR-001..015 | AC-001..043 |
| `iam-users` | CRUD người dùng, provisioning, role governance | BR-020..028 | UC-011..016 | FR-016..023 | AC-044..057 |
| `iam-roles` | RBAC: role, permission catalog, policy assignment, governance | BR-030..038 | UC-017..025 | FR-024..034 | AC-058..078 |
| `iam-data-scope` | ABAC: policy chuẩn, operand/operator whitelist, RBAC AND ABAC, data scope filter | BR-040..046 | UC-026..030 | FR-035..041 | AC-079..091 |

Chi tiết use case và nguồn as-built: `docs/iam/README.md`.

### 1.2 ADR liên quan (không chép lại nội dung)

| ADR | Quyết định IAM cần dùng |
|---|---|
| [`2026-08-14_platform_rbac-abac-authorization.md`](../_shared/adr/2026-08-14_platform_rbac-abac-authorization.md) | Mô hình RBAC (Permission trên RoleClaim) + ABAC (Policy/PolicyRule), Role Governance (D1–D20), Operand registry, Per-role path (Q8), Data Scope Filter (§5.11) |
| [`docs/_shared/adr/identity-requirement.md`](../_shared/adr/identity-requirement.md) | Bản chi tiết thiết kế RBAC+ABAC (nguồn song song với ADR trên, as-built README đã trỏ cả hai) |
| [`2026-08-01_platform_current-user-tenant.md`](../_shared/adr/2026-08-01_platform_current-user-tenant.md) | `ICurrentUser`/`ICurrentTenant` tách biệt — home tenant (D5, trên identity user) vs current/working tenant (`ICurrentTenant`, sau switch) |
| [`2026-11-19_platform_realm-scope-lock.md`](../_shared/adr/2026-11-19_platform_realm-scope-lock.md) | Realm Platform/App (D1), xác định tenant/org theo phiên (D2, TH1–TH4), khoá 2 mức (D4), quyền theo tenant gốc sau switch (D2.1) — **Proposed**, IAM kế thừa làm nền cho FR-002, FR-005 |

Các mục **mới** trong tài liệu này (session tracking, password expiration/history, permission thắt chặt context switch) là **đề xuất chưa implement** — xem §8, cần DEC/ADR bổ sung trước khi code, không sửa trực tiếp 4 ADR trên.

### 1.3 Phụ thuộc

```text
IAM phụ thuộc:
  Platform.DDD.Domain            — ICurrentUser<T>, ICurrentTenant, IWorkContext<T>
  Platform.Orgs.Abstractions     — IOrgCatalog (đọc Org khi login App)
  Platform.Tenants               — ITenantManager (đọc Tenant khi login App/Platform)
  Platform.Caching (đề xuất)     — backing store cho revoked-jti cache (§4.5, §5.3)
  Platform.OrgStructure.Abstractions (đề xuất, doc-debt #4 README) — operand OrganizationalUnitPath khi ABAC mở sang site Platform

IAM được dùng bởi: mọi module nghiệp vụ cần [Authorize] + IAuthorizationEngine / IDataScopeFilter
  (Catalog, OrgStructure, Numbering, … — xem AppApiControllerBase / PlatformApiControllerBase)
```

Ngoài phạm vi: chi tiết scheme ApiKey/Basic/Cognito (xem skill `minipower-backend-authentication-dotnet`), UI/UX chi tiết, Policy DSL lồng nhau.

---

## 2. Data Model (ERD)

Schema Postgres `identity` (shared Identity store — ADR rbac-abac C14; bảng dùng quoted PascalCase như code hiện tại, không snake_case).

### 2.1 Bảng hiện có (ASP.NET Identity)

| Bảng | Vai trò | Ghi chú |
|---|---|---|
| `identity."AspNetUsers"` | User | `IdentityDbContextBase.Users` — entity `User : IdentityUser<Guid>` |
| `identity."AspNetRoles"` | Role | `IdentityDbContextBase.Roles` — entity `Role : IdentityRole<Guid>` |
| `identity."AspNetUserRoles"` | User↔Role | `IdentityUserRole<Guid>` |
| `identity."AspNetUserClaims"` | Subject attributes (ABAC) | `OrganizationalUnitId`, `UnitType`, `LegalEntityId`, `ApproveLimit`, … |
| `identity."AspNetRoleClaims"` | Permission / Policy trên Role | `ClaimType = "Permission"` hoặc `"Policy"` |

### 2.2 Bảng mở rộng hiện có

| Bảng | Vai trò | Nguồn |
|---|---|---|
| `identity."Policies"` | Gốc chính sách ABAC (`Code`, `Name`, `ResourceType?`, `Action?`, `IsSystemPolicy`) | `frameworks/Platform.Authorization/Domain/Policy.cs` |
| `identity."PolicyRules"` | Điều kiện của Policy (`LeftOperand`, `Operator`, `RightOperand`, `Order`) | `frameworks/Platform.Authorization/Domain/PolicyRule.cs` |
| `identity."UserRefreshTokens"` | Refresh token site App (`TokenHash` SHA-256, `ExpiresAtUtc`, `RevokedAtUtc`) | `IdentityDbContextBase.OnModelCreating` |

**Cột hiện có trên `User`** (đã implement, không phải đề xuất): `TenantId`, `OrgId`, `OrganizationalUnitId`, `UnitType` (nullable Guid/string — ADR rbac-abac D5/C17), `SecurityStamp` (ASP.NET Identity chuẩn, chưa được dùng để revoke token — xem §4.5), `AccessFailedCount`, `LockoutEnd`.

**Cột hiện có trên `Role`**: `RoleLevel` (int, mặc định 100), `IsSystemRole` (bool), `DisplayName`.

### 2.3 Bảng mới (đề xuất)

#### `User.PasswordChangedAt` (cột mới trên `AspNetUsers`)

```sql
ALTER TABLE identity."AspNetUsers"
    ADD COLUMN "PasswordChangedAt" timestamp without time zone NULL;
-- NULL = chưa từng ghi nhận (user tạo trước khi có cột này) → migration backfill = CreatedAt hoặc NOW().
```

#### `identity."PasswordHistories"`

```sql
CREATE TABLE identity."PasswordHistories" (
    "Id"             uuid PRIMARY KEY,
    "UserId"         uuid NOT NULL REFERENCES identity."AspNetUsers" ("Id") ON DELETE CASCADE,
    "PasswordHash"   varchar(512) NOT NULL,   -- cùng format IPasswordHasher<User> đang dùng cho AspNetUsers.PasswordHash
    "CreatedAtUtc"   timestamp without time zone NOT NULL
);

CREATE INDEX "IX_PasswordHistories_UserId_CreatedAtUtc"
    ON identity."PasswordHistories" ("UserId", "CreatedAtUtc" DESC);
```

Dùng để chặn tái sử dụng N mật khẩu gần nhất (FR-006 mở rộng). Ghi 1 dòng mỗi lần đổi mật khẩu thành công (kể cả lần đặt đầu); đọc N dòng mới nhất theo `UserId` để so sánh hash mới với `IPasswordHasher.VerifyHashedPassword`.

#### `identity."UserSessions"`

```sql
CREATE TABLE identity."UserSessions" (
    "Id"               uuid PRIMARY KEY,
    "UserId"           uuid NOT NULL REFERENCES identity."AspNetUsers" ("Id") ON DELETE CASCADE,
    "Realm"            varchar(16)  NOT NULL,   -- "platform" | "app" — khớp AccountRealms
    "TenantId"         uuid NULL,               -- chụp tại lúc đăng nhập (home tenant, không đổi theo switch)
    "OrgId"            uuid NULL,
    "RefreshTokenId"   uuid NULL REFERENCES identity."UserRefreshTokens" ("Id"), -- NULL ở realm platform cho tới khi fix V14 (§8)
    "CurrentJti"       varchar(64)  NOT NULL,   -- jti của access token còn hiệu lực gần nhất cho session này
    "IpAddress"        varchar(64)  NULL,
    "UserAgent"        varchar(256) NULL,
    "CreatedAtUtc"     timestamp without time zone NOT NULL,
    "LastSeenAtUtc"    timestamp without time zone NOT NULL,
    "ExpiresAtUtc"     timestamp without time zone NOT NULL,  -- hạn của refresh token (hoặc access token nếu platform chưa có refresh)
    "RevokedAtUtc"     timestamp without time zone NULL,
    "RevokedReason"    varchar(32)  NULL        -- "self-logout" | "admin-force" | "evicted-oldest" | "password-changed"
);

CREATE INDEX "IX_UserSessions_UserId" ON identity."UserSessions" ("UserId");
CREATE INDEX "IX_UserSessions_TenantId" ON identity."UserSessions" ("TenantId") WHERE "TenantId" IS NOT NULL;
CREATE UNIQUE INDEX "UQ_UserSessions_CurrentJti" ON identity."UserSessions" ("CurrentJti");
```

Mỗi lần login = 1 dòng (cả Platform và App). Mỗi lần refresh access token chỉ **cập nhật** `CurrentJti` + `LastSeenAtUtc` của dòng đang có — không tạo dòng mới (một refresh-token lineage = một "phiên" người dùng thấy trong danh sách, đúng FR-010).

### 2.4 Quan hệ (ERD logic)

```text
AspNetUsers ──1:N── AspNetUserRoles ──N:1── AspNetRoles
AspNetUsers ──1:N── AspNetUserClaims               (attributes ABAC)
AspNetRoles ──1:N── AspNetRoleClaims               (Permission | Policy→Code)
Policies    ──1:N── PolicyRules
AspNetUsers ──1:N── UserRefreshTokens              (hiện có — site App)
AspNetUsers ──1:N── PasswordHistories              (mới)
AspNetUsers ──1:N── UserSessions                   (mới)
UserSessions ──0:1── UserRefreshTokens             (mới — FK tuỳ chọn, NULL ở site Platform)
```

### 2.5 Cột & ràng buộc chính

| Bảng | Ràng buộc | Lý do |
|---|---|---|
| `AspNetUsers` | 1 user ↔ đúng 1 trong hai: (`OrgId` set, `TenantId` set) **hoặc** (`TenantId` set, `OrgId` null) | BR account scope — kiểm ở application layer (CHECK constraint SQL không đơn giản vì cả hai cột cùng nullable; validate ở `CreateUserCommandHandler`) |
| `PasswordHistories` | `UQ` không bắt buộc — cho phép lặp hash cũ theo thời gian nếu người dùng đổi vòng lại trước hạn giữ lịch sử (hiếm) | So khớp bằng verify hash runtime, không bằng UNIQUE |
| `UserSessions` | `UQ("CurrentJti")` | Tra 1 lần trong `IRevokedTokenCache` khi validate token; đồng thời audit "ai đang là session của jti này" |
| `UserSessions` | `RevokedAtUtc IS NULL AND ExpiresAtUtc > now()` = "đang hoạt động" | Dùng cho FR-010 (xem danh sách) và FR-013 (giới hạn đồng thời) |

---

## 3. Component / Package Structure

### 3.1 Sơ đồ package (as-built + đề xuất mới đánh dấu `[MỚI]`)

```text
frameworks/
  Platform.Authentication.*                 ← AuthN: JWT/ApiKey/Basic/Cognito, password policy, CurrentUser
  │ IPasswordPolicyValidator / IPasswordPolicyProvider   (hiện có — mở rộng PasswordPolicyOptions §4.6)
  │ AccessTokenClaims / AccessTokenRealm / PlatformAuthenticationSchemes
  │ [MỚI] IRevokedTokenCache                             — single-session revocation (§4.5)
  │
  Platform.Authentication.Identity          ← store danh tính dùng chung: entity User, Role (không EF)
  │
  Platform.Authorization                    ← engine RBAC+ABAC (không EF)
  │ Domain/Policy.cs, Domain/PolicyRule.cs
  │ Services/AuthorizationEngine.cs, Services/DataScopeFilter.cs
  │ Abstractions/IPermissionProvider.cs, IPolicyProvider.cs, IOperandResolver.cs
  │ Operands/IOperandRegistry.cs
  │ RoleGovernance (IRoleGovernanceValidator)
  │
  Platform.Authorization.EntityFramework    ← store EF: IdentityDbContextBase, EntityConfigurations, seeder
  │ Persistence/IdentityDbContextBase.cs    — DbSet<Role/User/Policy/PolicyRule/UserRefreshToken>
  │ [MỚI] + DbSet<UserSession>, DbSet<PasswordHistory>
  │ [MỚI] EntityConfigurations/UserSessionConfiguration.cs, PasswordHistoryConfiguration.cs

modules/identity/
  Platform.Modules.Account                  ← Login, Logout, Profile, Forgot/Change Password
  │ Commands/AppLoginCommandHandler.cs, PlatformLoginCommandHandler.cs, AppRefreshTokenCommandHandler.cs
  │ Commands/ChangePasswordCommandHandler.cs, ForgotPasswordCommand*.cs
  │ Services/AccountAccessTokenIssuer.cs, AppRefreshTokens.cs (static helper), AppSessionLock.cs
  │ [MỚI] Services/UserSessions.cs      — static helper, cùng pattern AppRefreshTokens: tạo/cập nhật/thu hồi dòng UserSessions
  │ [MỚI] Services/PasswordHistories.cs — static helper: ghi + kiểm trùng N gần nhất
  │ [MỚI] Commands/ListMySessionsQuery, RevokeMySessionCommand, AdminForceLogoutCommand
  │ Abstractions/IPlatformLoginCatalogService.cs, IAppIdentityStore.cs

  Platform.Modules.Account.Api               ← Controllers: PlatformAccountController, AppAccountController, PlatformLoginCatalogController
  │ [MỚI] endpoint GET /sessions, DELETE /sessions/{id}

  Platform.Modules.IdentityAdmin             ← CRUD User/Role, assign Permission/Policy, role governance
  │ Commands/CreateUserCommandHandler.cs, UpdateRoleCommandHandler.cs,
  │           AssignPolicyToRoleCommandHandler.cs, RemovePolicyFromRoleCommandHandler.cs,
  │           AssignPermissionToRoleCommandHandler.cs, SetRolePermissionsCommand.cs
  │ Abstractions/IPermissionCatalogProvider.cs
  │ [MỚI] Commands/ForceLogoutUserCommand — revoke mọi UserSessions của 1 user (FR-012)

  Platform.Modules.IdentityAdmin.Api         ← Controllers: Users, Roles, AuthorizationCatalog, Policies (Platform + App)
```

### 3.2 Component & trách nhiệm

| Component | Trách nhiệm | Trace FR |
|---|---|---|
| `AppLoginCommandHandler` / `PlatformLoginCommandHandler` | Xác thực username+password theo đúng site, kiểm khoá (sau mật khẩu), phát token | FR-001, FR-002 |
| `AccountAccessTokenIssuer` | Build JWT: `sub`, `jti`, realm, tenant/org claim, `access_mode=readonly`; **mở rộng** thêm `security_stamp` claim | FR-001, FR-002, §4.5 |
| `AppRefreshTokenCommandHandler` + `AppRefreshTokens` | Đổi refresh token lấy access token mới, kiểm khoá lại | FR-004 |
| `AppSessionLock` | Kiểm `CatalogLockLevel` của tenant/org, quyết định chặn đăng nhập hay chỉ đọc | FR-001, FR-002 (một phần) |
| `IPasswordPolicyValidator` / `IPasswordPolicyProvider` | Validate độ mạnh mật khẩu theo cấu hình hoặc per-tenant storage; **mở rộng** `MaxAgeDays`/`WarnBeforeDays`/`HistoryCount` | FR-006, FR-007 |
| `[MỚI] PasswordHistories` | Ghi + kiểm tái sử dụng N mật khẩu gần nhất | FR-006 (mở rộng BR) |
| `[MỚI] UserSessions` | Tạo dòng khi login, cập nhật khi refresh, thu hồi khi logout/force-logout/evict | FR-010, FR-011, FR-012, FR-013 |
| `[MỚI] IRevokedTokenCache` | Cache phân tán `jti` đã thu hồi (TTL = hạn còn lại của access token) — chặn 1 phiên cụ thể không cần đổi `SecurityStamp` | FR-011, FR-012 |
| `IRoleGovernanceValidator` | `CanManageRoleAsync` (RoleLevel strictly lower), grant-scope Permission/Policy | FR-024, FR-027, FR-028, FR-029, FR-030, FR-032, iam-users role governance |
| `AssignPolicyToRoleCommandHandler` / `RemovePolicyFromRoleCommandHandler` | Gán/gỡ Policy vào RoleClaim, chặn vượt grant-scope, wildcard bypass khi actor có `*` | FR-032 |
| `AssignPermissionToRoleCommandHandler` / `SetRolePermissionsCommand` | Gán/thay permission cho Role | FR-029, FR-030, FR-031 |
| `IPermissionCatalogProvider` | Danh mục permission (Platform/App catalog), kiểm full-access, kiểm quyền quản lý policy | FR-033 |
| `AuthorizationEngine` (`IAuthorizationEngine`) | `HasPermissionAsync` (RBAC), `EvaluatePoliciesAsync`/`AuthorizeAsync` (ABAC per-role path OR, AND trong 1 role) | FR-039 |
| `DataScopeFilter` (`IDataScopeFilter`) | Dịch Policy của user thành `Expression<Func<T,bool>>` → SQL WHERE | FR-037, FR-039, FR-040 |
| `IOperandRegistry` / `IOperandResolver` | Whitelist operand `User.*`/`Resource.*`, resolve giá trị lúc evaluate | FR-035, FR-036, FR-041 |
| `IPolicyProvider` | CRUD/đọc Policy + PolicyRules, cache theo code | FR-035, FR-036 |
| `CreateUserCommandHandler` / `UpdateUserCommandHandler` / `DeleteUserCommandHandler` | CRUD user, soft-delete, nhiều role | FR-016, FR-019, FR-020, FR-021 |
| `IPlatformCatalogAdminProvisioner` (Tenants/Orgs module) | Auto-tạo `TENANT_ADMIN` / `ORG_ADMIN` khi tạo tenant/org | FR-022, FR-023 |
| `[MỚI] Tenant.SwitchChild` / `Tenant.AccessChildOrg` permission check trong `OrgFirstRequestScopeResolver` | Thắt chặt TH2/TH4 của ADR realm-scope-lock §5.2 bằng permission tường minh | FR-005 |

### 3.3 Dependency graph (ranh giới — không đổi hướng)

```text
Account          → Authentication + Identity store                 (không Authorization — C12)
IdentityAdmin    → Authentication + Identity store + Authorization  (C13)
Authorization    → (không gì trong khối identity — chỉ userId/interface, D14)
Authorization.EF → Authorization + Identity store + ORM.EntityFramework
Identity store   → Authentication
Authentication   → (không) Account | Authorization | IdentityAdmin
```

Chi tiết đầy đủ + lý do từng mũi tên: ADR rbac-abac §5.0.

### 3.4 DI registration (Host)

```csharp
builder.AddPlatformAuthentication(...)                 // + AddIdentity<User, Role>()
builder.AddPlatformAuthorization();
builder.AddPlatformAuthorizationEntityFramework();      // + [MỚI] cấu hình UserSession/PasswordHistory
builder.AddPlatformAuthorizationOperands(o => o.AddUserClaim("ApproveLimit")...);
services.AddAccountApplication();
services.AddIdentityAdminApplication();
// [MỚI]
services.AddSingleton<IRevokedTokenCache, RedisRevokedTokenCache>(); // qua Platform.Caching
```

---

## 4. Key Flows

### 4.1 Login flow (Platform + Tenant)

```text
Platform (PlatformLoginCommandHandler):
  username + password
    → platformIdentity.Users.FindByNameAsync
    → IsLockedOutAsync?            → 403 AccountLocked (khoá chỉ xét SAU bước này — không leak trước xác thực)
    → CheckPasswordAsync
        sai → AccessFailedAsync (tăng counter, ASP.NET Identity lockout tự động)
        đúng → ResetAccessFailedCountAsync
    → user.TenantId/OrgId phải NULL (tài khoản Platform)   → sai → 403 NotPlatformAccount
    → [MỚI] PasswordChangedAt quá MaxAgeDays?  → vẫn phát token, gắn claim pwd_expired=true (§4.6)
    → tokens.Issue(realm=Platform, includeTenantClaim=false)
    → [MỚI] UserSessions.CreateAsync(userId, realm=platform, jti, ...)
    → trả AccessToken (RefreshToken rỗng — gap V14, xem §8)

Tenant/App (AppLoginCommandHandler):
  username + password + (tenant từ domain/header, org từ header)
    → ITenantManager.GetByIdAsync(tenantId)  → không có → BusinessException TenantUnavailable
    → IOrgCatalog.GetAsync(orgId, tenantId)  → không có → OrgUnavailable
    → BeginScope(tenantId) để identity store trỏ đúng CSDL tenant (ADR realm-scope-lock D2.1)
    → tìm user theo NormalizedUserName + TenantId trong CSDL tenant đó
    → verify password (PasswordHasher)       sai → AccessFailedCount++, InvalidCredentials
    → user.OrgId phải == org.Id              sai → InvalidCredentials (không lộ "org sai" riêng — cùng mã)
    → AppSessionLock.RequireUsableAsync(tenant, org)   → khoá đọc-ghi → Forbidden; khoá ghi → readOnly=true
    → reset AccessFailedCount
    → [MỚI] PasswordChangedAt quá hạn? → pwd_expired=true
    → AppRefreshTokens.IssueAsync → refresh token (hash lưu UserRefreshTokens)
    → tokens.Issue(realm=App, includeTenantClaim=true, readOnly)
    → [MỚI] UserSessions.CreateAsync(..., refreshTokenId, jti) — nếu đã đạt giới hạn đồng thời (FR-013) thì evict session cũ nhất trước
    → trả AccessToken + RefreshToken
```

Site xác định theo **domain** (App) hoặc theo route `/platform/...` (Platform) — không có bước chọn tay (ADR realm-scope-lock D1).

### 4.2 Context switch flow (FR-005)

```text
Request đã đăng nhập App, gửi kèm X-Tenant-Id / X-Org-Id khác phiên:
  → OrgFirstRequestScopeResolver phân loại TH1–TH4 (ADR realm-scope-lock §5.2)

TH2 (đổi cả tenant lẫn org — tài khoản cấp Tenant chuyển sang tenant con):
  [MỚI] → yêu cầu actor có permission "Tenant.SwitchChild"  → thiếu → 403 (đóng rủi ro "chấp nhận" của ADR §6)
  → tenant đích phải là tenant trong phiên hoặc tenant con (mọi cấp)         → sai → 403 OutOfScope (97002)
  [MỚI] → org đích thuộc tenant con            → yêu cầu thêm permission "Tenant.AccessChildOrg" → thiếu → 403
  → org đích thuộc tenant trong phiên (không phải tenant con)               → không cần 2 permission trên (TH4 thường)

TH4 (chỉ đổi org, cùng tenant):
  → org phải thuộc tenant trong phiên           → sai → 403 OutOfScope
  → không cần permission riêng — Org là ngữ cảnh làm việc trong cùng tenant

Sau khi đổi phạm vi thành công (mọi TH):
  → Quyền (permission/policy) vẫn đọc từ HOME tenant của tài khoản (token), KHÔNG đọc theo tenant đã chuyển sang
    (ADR realm-scope-lock D2.1 — "Chị Lan" case)
  → Dữ liệu trả về thuộc tenant/org ĐÍCH (đã chuyển sang)
```

`Tenant.SwitchChild`/`Tenant.AccessChildOrg` là permission RBAC thường (seed, gán vào Role qua IdentityAdmin) — **có permission = vào được mọi tenant con / mọi org tenant con**, không phân theo từng tenant con cụ thể (khớp mô tả nghiệp vụ "Having permission = access ALL child tenants").

### 4.3 RBAC + ABAC authorization flow

```text
Request được bảo vệ ([Authorize] + permission cụ thể, ví dụ "Expense.Approve")
  → AuthorizationEngine.HasPermissionAsync(userId, permission)
      role nào của user cấp permission này? (wildcard "*"/"System.All" cũng tính)
      KHÔNG có → 403, dừng — KHÔNG chạy ABAC (fail-fast, C9)
  → user có role wildcard "*"            → bỏ qua ABAC hoàn toàn (chỉ Admin — V1 đã chốt: TenantAdmin/OrgAdmin KHÔNG wildcard,
                                             luôn seed kèm policy SameTenant/SameOrg tương ứng)
  → EvaluatePoliciesAsync(userId, permission, resource)
      mỗi role đang cấp permission này = 1 "path"
      path(role) = AND tất cả Policy gán trên role đó
      policy    = OR các PolicyRule theo Order (OR semantics v1 — seed OWNER_OR_SAME_DEPT kiểu này)
      kết quả  = OR tất cả path (per-role path — Q8): ít nhất 1 role path PASS → ALLOW
  → ALLOW / DENY (+ Reason)

Danh sách (list/search) — không load-all-rồi-filter:
  → DataScopeFilter.ApplyFilterAsync(query, userId, permission)
      dịch policy PASS thành Expression<Func<T,bool>> → EF dịch SQL WHERE (giá trị user là tham số, IN → = ANY(@p))
      không permission nào cấp → query.Where(false)   (SQL WHERE FALSE)
      wildcard                 → trả nguyên query (không lọc)
```

Chi tiết đầy đủ semantics AND/OR, operand resolver, ví dụ Expense.Approve: ADR rbac-abac §5.9–§5.11.

### 4.4 Role governance flow

```text
Actor thực hiện lệnh IdentityAdmin (tạo/sửa Role, gán Permission/Policy, quản lý User):

1. RoleLevel:  Actor.MaxRoleLevel STRICTLY > TargetRole.RoleLevel      (C5 — IRoleGovernanceValidator.CanManageRoleAsync)
2. Permission grant-scope:
     gán Permission X        → actor phải ĐANG CÓ permission X (hoặc wildcard "*")       (C6)
3. Policy grant-scope:
     gán Policy P             → actor phải ĐANG CÓ policy P (hoặc wildcard "*" — V3 đã xử lý:
                                 AssignPolicyToRoleCommandHandler bỏ qua check khi actorHasWildcard)
     gỡ Policy P (mở rộng phạm vi role đích) → actor phải giữ đúng tập policy còn lại sau khi gỡ (V8 — ngữ nghĩa đảo với gán)
4. User management (FR-016, FR-019..021):
     actor chỉ tạo/sửa/xoá user có HighestRoleLevel STRICTLY THẤP HƠN actor.MaxRoleLevel
5. Tenant/Org scope (V7 — "chỉ tài khoản nền tảng quản trị user tenant khác"):
     actor không phải Platform → chỉ quản lý user CÙNG TenantId (+ cùng OrgId nếu actor cấp Org)

System Role (ADMIN/TENANT_ADMIN/ORG_ADMIN, IsSystemRole=true): không CRUD Permission/Policy/đổi tên/xoá — chặn ở handler
trước khi chạm RoleGovernanceValidator.
```

Trạng thái implement từng điểm theo code hiện tại: ADR rbac-abac §7.2 (bảng C1–C17, D1–D20) — IAM kế thừa nguyên trạng, không lặp lại.

### 4.5 Session management flow (revocation) — đề xuất mới

```text
Đăng xuất một phiên (của chính mình, FR-011, hoặc admin force, FR-012):
  → tìm UserSessions theo Id (+ kiểm thuộc đúng user, hoặc actor có quyền quản trị)
  → UPDATE UserSessions SET RevokedAtUtc=now(), RevokedReason=...
  → IRevokedTokenCache.RevokeAsync(session.CurrentJti, ttl: session.ExpiresAtUtc - now())
  → nếu có RefreshTokenId: UPDATE UserRefreshTokens SET RevokedAtUtc=now()  (chặn luôn refresh tiếp)

Mỗi request mang access token (JWT Bearer OnTokenValidated, [MỚI]):
  → đọc claim "jti"
  → IRevokedTokenCache.IsRevokedAsync(jti)?  → có → Fail() (401, token đã bị thu hồi)
  → [MỚI] đọc claim "security_stamp" (hash) so với User.SecurityStamp hiện tại trong DB/cache
      lệch → Fail() (401) — bắt được TOÀN BỘ phiên cũ ngay khi đổi mật khẩu / admin "đăng xuất mọi nơi",
      không cần biết từng jti (khác & bổ sung cho cơ chế theo-từng-session ở trên)

Đổi mật khẩu thành công (FR-006) hoặc admin "force logout toàn bộ" (biến thể FR-012):
  → UserManager.UpdateSecurityStampAsync(user)     — bump stamp, mọi token cũ tự fail ở bước trên
  → UPDATE UserSessions SET RevokedAtUtc=now() WHERE UserId=... AND RevokedAtUtc IS NULL
    (đồng bộ để FR-010/FR-012 hiển thị đúng — stamp check là tuyến phòng vệ, không phải nguồn hiển thị)

Giới hạn phiên đồng thời (FR-013), lúc login:
  → COUNT UserSessions đang hoạt động (UserId, Realm, RevokedAtUtc IS NULL, ExpiresAtUtc > now())
  → nếu >= giới hạn cấu hình: thu hồi phiên CŨ NHẤT (theo LastSeenAtUtc) — cùng 2 bước revoke ở trên — rồi mới tạo phiên mới
```

**Vì sao 2 tầng (jti cache + security stamp) chứ không chỉ 1:** thu hồi 1 phiên cụ thể (FR-011) không nên ảnh hưởng các phiên khác của cùng user — chỉ `jti` cache làm được điều đó mà không bump `SecurityStamp` (vốn vô hiệu hoá toàn bộ). Đây là mẫu hình chuẩn ASP.NET Identity (`SecurityStamp` cho "đăng xuất toàn cục", danh sách access-token riêng cho "đăng xuất từng thiết bị") — không phải cơ chế tự nghĩ mới.

Hạ tầng cache cho `IRevokedTokenCache` dùng chung với nhu cầu cache `AuthorizationSnapshot` (ADR rbac-abac §5.12, D13 — hiện 🔴 chưa implement); nên giải quyết cùng lúc, xem §8.

### 4.6 Password change + expiration flow — đề xuất mới cho phần hết hạn/lịch sử

```text
Đổi mật khẩu (FR-006, flow nền đã có — ChangePasswordCommandHandler):
  → IPasswordPolicyValidator.ValidateAsync(newPassword, scope)   — độ mạnh (MinLength/RequireDigit/…)
  → [MỚI] nếu EnableHistory(scope): so newPassword với N PasswordHistories gần nhất (PasswordHasher.VerifyHashedPassword)
          trùng → reject (lỗi nghiệp vụ, không đổi)
  → UserManager.ChangePasswordAsync (tự bump SecurityStamp theo hành vi chuẩn ASP.NET Identity)
  → [MỚI] ghi PasswordHistories (UserId, hash MỚI, now)
  → [MỚI] User.PasswordChangedAt = now()
  → (tuỳ policy) thu hồi các session khác — xem §4.5

Mỗi lần login thành công, SAU khi xác thực (FR-007):
  → [MỚI] nếu EnableExpiration(scope) VÀ now - PasswordChangedAt > MaxAgeDays:
        vẫn phát token (không chặn đăng nhập) nhưng gắn claim pwd_expired=true
        → middleware chặn mọi route trừ danh sách đóng (đổi mật khẩu, đăng xuất, refresh) — cùng mẫu
          ReadOnlyRequestFilter của ADR realm-scope-lock §5.4, danh sách allowlist kiểm bằng test kiến trúc
  → nếu còn trong WarnBeforeDays (chưa quá hạn): trả thêm field cảnh báo (không chặn) trong response login

Bật/tắt theo tenant (FR-007, iam-auth BR):
  → IPasswordPolicyProvider.GetPolicyAsync(scope) — PasswordPolicyScope đã phân biệt Configuration vs Storage (per-tenant)
  → [MỚI] mở rộng PasswordPolicyOptions: EnableExpiration, MaxAgeDays, WarnBeforeDays, EnableHistory, HistoryCount
```

---

## 5. Cross-cutting Concerns

### 5.1 Security

- Không log mật khẩu, token, `TokenHash`/`PasswordHash` ra ngoài; `PasswordHistories.PasswordHash` dùng cùng `IPasswordHasher<User>` (không hash riêng/yếu hơn).
- Lock check **sau** verify password (đã implement ở cả 2 handler login) — không lộ trạng thái khoá cho kẻ chưa biết mật khẩu đúng.
- Refresh token lưu **hash** (SHA-256), không lưu plaintext — đã implement (`AppRefreshTokens.Hash`).
- JWT hiện thiếu `iss`/`aud` validate đầy đủ (gap V14 đã ghi trong ADR rbac-abac) — IAM kế thừa, không mở rộng thêm claim nhạy cảm (`security_stamp` chỉ là hash, không phải giá trị gốc).
- `IRevokedTokenCache`/`UserSessions` không log IP/UserAgent vào tài liệu nghiệp vụ hay ví dụ — dữ liệu runtime thật, không đưa vào `docs/`.

### 5.2 Multi-tenancy

- Mỗi tenant một CSDL riêng (hoặc hybrid) — `IAppIdentityStore.DbContext` resolve theo `ICurrentTenantAccessor`/`BeginScope`. Login App **ghim tenant đã kiểm** trước khi mở identity store (ADR realm-scope-lock D2.1) — không theo header/ambient sau MultiOrgMiddleware.
- `UserSessions`/`PasswordHistories` nằm **trong CSDL của tenant** đó (cùng `IdentityDbContextBase` mà tenant dùng) — không có bảng tổng trên Master; admin Platform muốn xem session của toàn bộ tenant phải truy vấn qua từng tenant DB (không phải nhu cầu v1).
- Site Platform dùng CSDL Master riêng (không TenantId/OrgId) — `UserSessions` của tài khoản Platform cũng nằm trên Master.

### 5.3 Caching (future)

| Cache | Trạng thái | Ghi chú |
|---|---|---|
| Policy definition cache (`CachedPolicyProvider`) | 🔴 Chưa đăng ký DI (ADR rbac-abac D13) | Invalidate khi đổi Role/Claim/Policy/PolicyRule |
| `AuthorizationSnapshot` (permission+policy đã resolve theo user) | 🔴 Chưa có type trong code (ADR §5.12) | Nên dùng chung hạ tầng cache với `IRevokedTokenCache` |
| `[MỚI] IRevokedTokenCache` | Đề xuất, chưa code | TTL = hạn còn lại access token; backing store: `Platform.Caching` (Redis khi có, memory khi không — theo skill `minipower-backend-caching-dotnet`) |
| `IOperandRegistry` | 🟢 Build 1 lần lúc khởi động (không phải runtime cache) | Không đổi khi đang chạy — đúng thiết kế (C7) |

Không cache `UserSessions`/`PasswordHistories` — hai bảng này đọc trực tiếp (tần suất thấp: login, xem danh sách phiên, đổi mật khẩu).

### 5.4 Realm separation

- Mọi API IAM thuộc đúng một vùng theo ADR realm-scope-lock D1: `/platform/...` (Platform) hoặc `/app/...` (App); `/me`, login, refresh là API dùng chung/công khai theo danh sách đóng.
- `UserSessions`/token revocation **không phân biệt** theo route mà theo `Realm` field trên bản ghi — 1 user Platform và 1 user App là 2 identity hoàn toàn khác nhau (2 site, 2 phiên trình duyệt riêng — D8), không có khái niệm "cùng user đăng nhập 2 site".
- `Tenant.SwitchChild`/`Tenant.AccessChildOrg` (§4.2) chỉ có ý nghĩa ở realm App — Platform không switch tenant/org (Platform vốn không gắn tenant).

---

## 6. Architecture Decisions (references)

| # | Quyết định | ADR / Mục |
|---|---|---|
| D1 | RBAC (Permission trên RoleClaim) + ABAC (Policy/PolicyRule), AND trong role / OR giữa role (per-role path) | rbac-abac D1–D4, D11, Q8 |
| D2 | `Policies`/`PolicyRules` — không nhồi rule vào ClaimValue JSON | rbac-abac D3, D4, §2.1 |
| D3 | Role Governance theo `RoleLevel` STRICTLY lower + grant-scope Permission/Policy | rbac-abac D5–D6, C5–C6 |
| D4 | Operand whitelist qua `IOperandRegistry`, đăng ký lúc khởi động, không runtime | rbac-abac D10, C7 |
| D5 | 7 policy chuẩn v1 (SameTenant/SameOrg/SameOrganizationalUnit/SameLegalEntity/WithinOuSubtree/OwnerOnly/ApproveLimit) | rbac-abac D9 (bản 2026-10-25) |
| D6 | Data Scope đẩy filter vào SQL WHERE, không load-all-then-filter | rbac-abac §5.11 |
| D7 | Tách Authentication / Authorization / Account / IdentityAdmin — không package nào tên `Identity` cho AuthZ | rbac-abac D14–D20, O7 |
| D8 | Realm Platform/App tách biệt, mỗi API đúng 1 vùng, mỗi site 1 phiên trình duyệt | realm-scope-lock D1, D8 |
| D9 | Tenant/org gửi kèm request chỉ dùng để xác định, phiên luôn lấy từ hồ sơ đã xác thực; TH1–TH4 | realm-scope-lock D2 |
| D10 | Quyền sau switch đọc theo tenant gốc (home), không theo tenant đang làm việc | realm-scope-lock D2.1 |
| D11 *(mới, đề xuất)* | Thắt TH2/TH4 bằng 2 permission `Tenant.SwitchChild`/`Tenant.AccessChildOrg` | §4.2 — cần DEC bổ sung cho D2/D2.1 của realm-scope-lock |
| D12 *(mới, đề xuất)* | Session tracking 2 tầng: `UserSessions` (DB, hiển thị/audit) + `IRevokedTokenCache` (cache, chặn runtime) + `SecurityStamp` claim (chặn toàn cục) | §4.5 — cần ADR/DEC riêng trước khi code |
| D13 *(mới, đề xuất)* | Password expiration/history mở rộng `PasswordPolicyOptions` hiện có, không tạo policy engine riêng | §4.6 — cần DEC riêng |

---

## 7. Truy vết (FR → component mapping)

| FR | Feature | Mô tả | Component chính |
|---|---|---|---|
| IAM-FR-001 | iam-auth | Đăng nhập site Platform | `PlatformLoginCommandHandler`, `AccountAccessTokenIssuer` |
| IAM-FR-002 | iam-auth | Đăng nhập site App qua tên miền | `AppLoginCommandHandler`, `ITenantManager`, `IOrgCatalog`, `AppSessionLock` |
| IAM-FR-003 | iam-auth | Đăng xuất | Account API — [MỚI] revoke `UserSessions` + `IRevokedTokenCache` |
| IAM-FR-004 | iam-auth | Làm mới phiên bằng refresh token | `AppRefreshTokenCommandHandler`, `AppRefreshTokens` |
| IAM-FR-005 | iam-auth | Chuyển ngữ cảnh làm việc | `OrgFirstRequestScopeResolver` + [MỚI] `Tenant.SwitchChild`/`Tenant.AccessChildOrg` |
| IAM-FR-006 | iam-auth | Đổi mật khẩu | `ChangePasswordCommandHandler`, `IPasswordPolicyValidator`, [MỚI] `PasswordHistories` |
| IAM-FR-007 | iam-auth | Bắt buộc đổi mật khẩu khi hết hạn định kỳ | [MỚI] `User.PasswordChangedAt`, mở rộng `PasswordPolicyOptions`, middleware allowlist |
| IAM-FR-008 | iam-auth | Yêu cầu đặt lại mật khẩu (quên mật khẩu) | `ForgotPasswordCommandHandler` |
| IAM-FR-009 | iam-auth | Đặt lại mật khẩu bằng đường dẫn từ email | `ResetPasswordCommandHandler` (Identity token) |
| IAM-FR-010 | iam-auth | Xem danh sách phiên đăng nhập của chính mình | [MỚI] `UserSessions` (query theo `UserId`) |
| IAM-FR-011 | iam-auth | Đăng xuất từ xa một phiên của chính mình | [MỚI] `UserSessions` revoke 1 dòng + `IRevokedTokenCache` |
| IAM-FR-012 | iam-auth | Quản trị buộc đăng xuất một tài khoản | [MỚI] `ForceLogoutUserCommand` (IdentityAdmin) — revoke toàn bộ `UserSessions` của user |
| IAM-FR-013 | iam-auth | Giới hạn số phiên đăng nhập đồng thời | [MỚI] `UserSessions` count + evict-oldest trong login flow |
| IAM-FR-014 | iam-auth | Xem hồ sơ cá nhân | `GetProfileQueryHandler` |
| IAM-FR-015 | iam-auth | Cập nhật hồ sơ cá nhân | `UpdateProfileCommandHandler` |
| IAM-FR-016 | iam-users | Tạo người dùng | `CreateUserCommandHandler`, `IRoleGovernanceValidator` |
| IAM-FR-017 | iam-users | Xem danh sách người dùng | `GetUsersQueryHandler` (lọc theo scope actor — V7) |
| IAM-FR-018 | iam-users | Xem chi tiết người dùng | `GetUserQueryHandler` |
| IAM-FR-019 | iam-users | Cập nhật thông tin người dùng | `UpdateUserCommandHandler` |
| IAM-FR-020 | iam-users | Cập nhật vai trò của người dùng | `UpdateUserCommandHandler` + `IRoleGovernanceValidator.CanAssignRoleAsync` |
| IAM-FR-021 | iam-users | Vô hiệu hoá (xoá mềm) người dùng | `DeleteUserCommandHandler` (soft delete, `LockoutEnd`/`IsActive`) |
| IAM-FR-022 | iam-users | Tự động tạo quản trị khách thuê (provisioning) | `IPlatformCatalogAdminProvisioner` (module Tenants) |
| IAM-FR-023 | iam-users | Tự động tạo quản trị tổ chức (provisioning) | `IPlatformCatalogAdminProvisioner` (module Orgs) |
| IAM-FR-024 | iam-roles | Tạo vai trò nghiệp vụ | `CreateRoleCommandHandler`, `IRoleGovernanceValidator.CanCreateRoleWithLevelAsync` |
| IAM-FR-025 | iam-roles | Xem danh sách vai trò | `GetRolesQueryHandler` |
| IAM-FR-026 | iam-roles | Xem chi tiết vai trò | `GetRoleQueryHandler` |
| IAM-FR-027 | iam-roles | Cập nhật vai trò nghiệp vụ | `UpdateRoleCommandHandler` (chặn `IsSystemRole`) |
| IAM-FR-028 | iam-roles | Xoá vai trò nghiệp vụ | `DeleteRoleCommandHandler` (chặn `IsSystemRole`) |
| IAM-FR-029 | iam-roles | Gán permission cho vai trò | `AssignPermissionToRoleCommandHandler` |
| IAM-FR-030 | iam-roles | Bỏ permission khỏi vai trò | `RemovePermissionFromRoleCommandHandler` |
| IAM-FR-031 | iam-roles | Đặt toàn bộ permission cho vai trò | `SetRolePermissionsCommand` |
| IAM-FR-032 | iam-roles | Gán / bỏ policy cho vai trò | `AssignPolicyToRoleCommandHandler`, `RemovePolicyFromRoleCommandHandler` |
| IAM-FR-033 | iam-roles | Xem danh mục quyền (permission catalog) | `IPermissionCatalogProvider` |
| IAM-FR-034 | iam-roles | Xem quyền của tôi | `IPermissionProvider.GetPermissionsAsync` |
| IAM-FR-035 | iam-data-scope | Xem danh sách chính sách phạm vi chuẩn | `IPolicyProvider` (list) |
| IAM-FR-036 | iam-data-scope | Xem chi tiết điều kiện một chính sách | `IPolicyProvider.GetPolicyByCodeAsync` + `PolicyRule` |
| IAM-FR-037 | iam-data-scope | Tự động gắn phạm vi khi tạo bản ghi mới | Auto-stamp `TenantId`/`OrgId`/`CreatedBy` — tầng `SaveChangesAsync`/interceptor của module nghiệp vụ, không riêng IAM |
| IAM-FR-038 | iam-data-scope | Chặn đổi phạm vi dữ liệu sang tenant/org khác | Validate ở handler Update của module nghiệp vụ, dùng `IOperandResolver`/`ICurrentTenant` làm nguồn đối chiếu |
| IAM-FR-039 | iam-data-scope | Kiểm tra quyền truy cập theo công thức RBAC AND ABAC | `AuthorizationEngine.AuthorizeAsync` |
| IAM-FR-040 | iam-data-scope | Áp dụng phạm vi theo cây cơ cấu tổ chức | `WithinOuSubtree` policy (`StartsWith` trên `OrganizationalUnitPath`) + `DataScopeFilter` |
| IAM-FR-041 | iam-data-scope | Ghi nhận yêu cầu chính sách phạm vi mới | Quy trình ngoài code — ghi vào `open-questions.md`/`doc-debt.md`, không có component runtime |

---

## 8. Việc còn mở / Rủi ro

| # | Việc / Rủi ro | Mức | Hướng xử lý |
|---|---|---|---|
| 1 | `UserSessions`/`PasswordHistories`/`IRevokedTokenCache` là thiết kế **mới, chưa code** — cần DEC/ADR riêng trước khi implement (không tự suy ra là đã chốt chỉ vì nằm trong SAD này) | Cao | Trình DEC-ARC mới (nối tiếp realm-scope-lock) trước khi mở sprint code |
| 2 | Site Platform hiện **không phát refresh token** (`PlatformLoginCommandHandler` trả `RefreshToken = string.Empty`) — gap đã ghi ở ADR rbac-abac V14. FR-013 (giới hạn phiên Platform) và việc hiển thị "phiên" Platform cần refresh-token-equivalent hoặc access-token-only session (TTL ngắn hơn) | Cao | Chốt cùng lúc khi implement V14 (JWT `iss`/`aud` + refresh token Platform) |
| 3 | Permission `Tenant.SwitchChild`/`Tenant.AccessChildOrg` (§4.2) đóng rủi ro "chấp nhận" TH2/TH4 của ADR realm-scope-lock §6 — ADR đó đang **Proposed**, chưa Accepted; permission mới phụ thuộc D2/D2.1 được chốt trước | Cao | Chờ realm-scope-lock Accepted, bổ sung amendment hoặc DEC riêng cho 2 permission này |
| 4 | `CachedPolicyProvider`/`AuthorizationSnapshot` vẫn 🔴 (ADR rbac-abac D13) — `IRevokedTokenCache` đề xuất dùng chung hạ tầng cache nhưng infra đó chưa có | Trung bình | Gộp 1 lượt thiết kế cache layer (Redis/memory) cho cả 2 nhu cầu, tránh làm 2 lần |
| 5 | Permission catalog chưa có whitelist cứng (ADR rbac-abac D19/V4 — 🔴) — `Tenant.SwitchChild`, `Tenant.AccessChildOrg` sẽ là permission string mới, cần đăng ký đúng chỗ ngay khi catalog whitelist được làm | Trung bình | Phối hợp với V4 khi team làm catalog permission |
| 6 | V7 (IdentityAdmin không kiểm tenant/org khi CRUD user) mới **"Nhận"** ở ADR rbac-abac §7.3 nhưng **chưa code** — FR-017/FR-016/FR-019..021 của IAM phụ thuộc việc này để đúng nghiệp vụ "TenantAdmin chỉ quản lý user cùng tenant" | Cao | Theo kế hoạch implement V7 của ADR rbac-abac, không lặp lại thiết kế ở đây |
| 7 | OrgStructure + ABAC cho site Platform (doc-debt #4, README iam) — operand `OrganizationalUnitPath` hiện chỉ có ở App | Trung bình | ADR riêng khi làm, ngoài phạm vi SAD này |
| 8 | TC (test case) và NFR của IAM chưa viết — SAD này chưa có input để QC viết `tc.md` đầy đủ cho phần mới (session, password expiration) | Trung bình | QC viết `tc.md` sau khi DEC ở mục 1–3 được duyệt |
| 9 | Đặt tên bảng mới dùng PascalCase quoted (`"UserSessions"`, `"PasswordHistories"`) để khớp convention hiện có (`"AspNetUsers"`, `"UserRefreshTokens"`) — khác với tên mô tả `user_sessions`/`password_history` trong yêu cầu gốc; cần xác nhận không có nơi nào đã giả định snake_case | Thấp | Xác nhận khi review SAD; đổi tên trước khi viết migration nếu người duyệt muốn khác |

---

_(Người duyệt + thời gian duyệt ghi khi review)_
