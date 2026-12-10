---
kind: DB
module: IAM
status: Draft
---

# DB — IAM (Data Model / ERD)

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-12-05 | SA | Draft |

Trích và chuẩn hoá từ `docs/iam/sad.md` §2 (Data Model). Schema Postgres **`identity`** — shared Identity store theo ADR [`2026-08-14_platform_rbac-abac-authorization.md`](../_shared/adr/2026-08-14_platform_rbac-abac-authorization.md) §C14. Tên bảng dùng **quoted PascalCase** khớp code hiện tại (`"AspNetUsers"`, `"UserRefreshTokens"`, …) — không đổi sang `snake_case`.

Các bảng đề xuất (`UserSessions`, `PasswordHistories`, cột `PasswordChangedAt`) là thiết kế **mới, chưa implement** — xem §7 Migration notes và SAD §8 trước khi code.

---

## 1. Bảng hiện có — ASP.NET Identity

| Bảng | Vai trò | Ghi chú |
|---|---|---|
| `identity."AspNetUsers"` | User | `IdentityDbContextBase.Users` — entity `User : IdentityUser<Guid>` |
| `identity."AspNetRoles"` | Role | `IdentityDbContextBase.Roles` — entity `Role : IdentityRole<Guid>` |
| `identity."AspNetUserRoles"` | User↔Role | `IdentityUserRole<Guid>` |
| `identity."AspNetUserClaims"` | Subject attributes (ABAC) | `OrganizationalUnitId`, `UnitType`, `LegalEntityId`, `ApproveLimit`, `OrganizationalUnitPath`, … |
| `identity."AspNetRoleClaims"` | Permission / Policy trên Role | `ClaimType = "Permission"` hoặc `"Policy"` |

## 2. Bảng mở rộng hiện có

| Bảng | Vai trò | Nguồn (code) |
|---|---|---|
| `identity."Policies"` | Gốc chính sách ABAC (`Code`, `Name`, `ResourceType?`, `Action?`, `IsSystemPolicy`) | `frameworks/Platform.Authorization/Domain/Policy.cs` |
| `identity."PolicyRules"` | Điều kiện của Policy (`LeftOperand`, `Operator`, `RightOperand`, `Order`) | `frameworks/Platform.Authorization/Domain/PolicyRule.cs` |
| `identity."UserRefreshTokens"` | Refresh token site App (`TokenHash` SHA-256, `ExpiresAtUtc`, `RevokedAtUtc`) | `IdentityDbContextBase.OnModelCreating` |

Chi tiết Policy/PolicyRule — xem `docs/iam/policy-catalog.md`.

## 3. Bảng mới (đề xuất) — session & password history

### 3.1 `User.PasswordChangedAt` (cột mới trên `AspNetUsers`)

```sql
ALTER TABLE identity."AspNetUsers"
    ADD COLUMN "PasswordChangedAt" timestamp without time zone NULL;
-- NULL = chưa từng ghi nhận (user tạo trước khi có cột này)
-- → migration backfill = CreatedAt hoặc NOW().
```

### 3.2 `identity."PasswordHistories"`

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

### 3.3 `identity."UserSessions"`

```sql
CREATE TABLE identity."UserSessions" (
    "Id"               uuid PRIMARY KEY,
    "UserId"           uuid NOT NULL REFERENCES identity."AspNetUsers" ("Id") ON DELETE CASCADE,
    "Realm"            varchar(16)  NOT NULL,   -- "platform" | "app" — khớp AccountRealms
    "TenantId"         uuid NULL,               -- chụp tại lúc đăng nhập (home tenant, không đổi theo switch)
    "OrgId"            uuid NULL,
    "RefreshTokenId"   uuid NULL REFERENCES identity."UserRefreshTokens" ("Id"), -- NULL ở realm platform cho tới khi fix gap V14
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

Mỗi lần login = 1 dòng (cả Platform và App). Mỗi lần refresh access token chỉ **cập nhật** `CurrentJti` + `LastSeenAtUtc` của dòng đang có — không tạo dòng mới (một refresh-token lineage = một "phiên" người dùng thấy trong danh sách).

## 4. Cột chính trên User / Role

**Cột hiện có trên `User`** (đã implement, không phải đề xuất):

| Cột | Kiểu | Ghi chú |
|---|---|---|
| `TenantId` | `uuid` NULL | Khách thuê (NULL cho tài khoản Platform) |
| `OrgId` | `uuid` NULL | Tổ chức (NULL cho tài khoản cấp Tenant) |
| `OrganizationalUnitId` | `uuid` NULL | Đơn vị trong cơ cấu tổ chức (ABAC D5/C17) |
| `UnitType` | `string` NULL | Loại đơn vị — tham chiếu danh mục dùng chung |
| `SecurityStamp` | ASP.NET Identity chuẩn | Chưa dùng để revoke token theo jti — xem §6 flow revocation ở SAD §4.5 |
| `AccessFailedCount` / `LockoutEnd` | ASP.NET Identity chuẩn | Lockout sau verify password (không leak trước xác thực) |

**Cột hiện có trên `Role`**: `RoleLevel` (int, mặc định 100), `IsSystemRole` (bool), `DisplayName`.

**Cột mới (đề xuất)**: `User.PasswordChangedAt` (timestamp, nullable) — xem §3.1.

## 5. Quan hệ (ERD logic)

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

## 6. Cột & ràng buộc chính

| Bảng | Ràng buộc | Lý do |
|---|---|---|
| `AspNetUsers` | 1 user ↔ đúng 1 trong hai: (`OrgId` set, `TenantId` set) **hoặc** (`TenantId` set, `OrgId` null) | BR account scope — kiểm ở application layer (CHECK constraint SQL không đơn giản vì cả hai cột cùng nullable; validate ở `CreateUserCommandHandler`) |
| `PasswordHistories` | `UQ` không bắt buộc — cho phép lặp hash cũ theo thời gian nếu người dùng đổi vòng lại trước hạn giữ lịch sử (hiếm) | So khớp bằng verify hash runtime, không bằng UNIQUE |
| `UserSessions` | `UQ("CurrentJti")` | Tra 1 lần trong `IRevokedTokenCache` khi validate token; đồng thời audit "ai đang là session của jti này" |
| `UserSessions` | `RevokedAtUtc IS NULL AND ExpiresAtUtc > now()` = "đang hoạt động" | Dùng cho FR-010 (xem danh sách) và FR-013 (giới hạn đồng thời) |

## 7. Migration notes

1. **`PasswordChangedAt`**: `ALTER TABLE` thêm cột nullable trước, backfill `CreatedAt` (hoặc `NOW()` nếu không có `CreatedAt` đáng tin) cho user hiện có trong cùng migration hoặc script riêng — không để NULL vĩnh viễn nếu tính năng hết hạn mật khẩu (FR-007) được bật ngay.
2. **`PasswordHistories`**: tạo bảng trống — không cần backfill lịch sử cũ (mật khẩu cũ không còn plaintext để hash lại); N gần nhất bắt đầu tính từ lần đổi mật khẩu đầu tiên sau khi bảng tồn tại.
3. **`UserSessions`**: tạo bảng trống — không tái tạo session cho các phiên đang hoạt động trước migration; phiên cũ (JWT đã phát hành) vẫn hợp lệ tới khi hết hạn tự nhiên (không có dòng `UserSessions` tương ứng, không hiển thị trong FR-010 nhưng vẫn truy cập được bình thường tới khi access token hết hạn).
4. Mỗi tenant **một CSDL riêng** (hoặc hybrid) — `UserSessions`/`PasswordHistories` nằm **trong CSDL của tenant** đó, không có bảng tổng trên Master. Site Platform dùng CSDL Master riêng — `UserSessions` của tài khoản Platform cũng nằm trên Master. Migration phải chạy trên **mọi** CSDL tenant đang hoạt động + Master, không chỉ một DB mẫu.
5. Các bảng/cột ở §3 **chưa implement** — cần DEC/ADR riêng (SAD §8, mục 1) trước khi viết migration thật; không chạy migration này trên môi trường production chỉ vì đã có DDL trong tài liệu.
6. Đặt tên bảng mới dùng PascalCase quoted (`"UserSessions"`, `"PasswordHistories"`) để khớp convention hiện có — cần xác nhận lại với người duyệt trước khi viết migration nếu có yêu cầu đổi khác (SAD §8, mục 9).

---

_(Nguồn: `docs/iam/sad.md` §2, §8. Không vá trực tiếp SAD khi file này lệch — cập nhật qua `_shared/changes/` nếu SAD đã Approved.)_
