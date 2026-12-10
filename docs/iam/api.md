---
id: "IAM-API-001"
kind: API
module: "IAM"
version: "—"
status: Draft
traces:
  refines:
    - "IAM-FR-001"
    - "IAM-FR-002"
    - "IAM-FR-003"
    - "IAM-FR-004"
    - "IAM-FR-005"
    - "IAM-FR-006"
    - "IAM-FR-007"
    - "IAM-FR-008"
    - "IAM-FR-009"
    - "IAM-FR-010"
    - "IAM-FR-011"
    - "IAM-FR-012"
    - "IAM-FR-013"
    - "IAM-FR-014"
    - "IAM-FR-015"
    - "IAM-FR-016"
    - "IAM-FR-017"
    - "IAM-FR-018"
    - "IAM-FR-019"
    - "IAM-FR-020"
    - "IAM-FR-021"
    - "IAM-FR-022"
    - "IAM-FR-023"
    - "IAM-FR-024"
    - "IAM-FR-025"
    - "IAM-FR-026"
    - "IAM-FR-027"
    - "IAM-FR-028"
    - "IAM-FR-029"
    - "IAM-FR-030"
    - "IAM-FR-031"
    - "IAM-FR-032"
    - "IAM-FR-033"
    - "IAM-FR-034"
    - "IAM-FR-035"
    - "IAM-FR-036"
    - "IAM-FR-037"
    - "IAM-FR-038"
    - "IAM-FR-039"
    - "IAM-FR-040"
    - "IAM-FR-041"
---

# IAM-API-001 — API Spec · IAM (Account · Session · Users · Roles · Authorization)

> Đặc tả HTTP API module IAM: đăng nhập, phiên làm việc, người dùng, vai trò & quyền (RBAC), chính sách phạm vi dữ liệu (ABAC). Khai quật as-built từ `modules/identity/Platform.Modules.Account*` và `modules/identity/Platform.Modules.IdentityAdmin*`, cộng các API mới theo quyết định nghiệp vụ đã chốt (session management, buộc đăng xuất, quên/đặt lại mật khẩu, refresh cho site Platform) — các mục này được đánh dấu **[NEW]** vì chưa có trong code. RBAC + ABAC chi tiết xem ADR `docs/_shared/adr/identity-requirement.md`; realm/scope/session lock xem ADR `docs/_shared/adr/2026-11-19_platform_realm-scope-lock.md`.

## 1. Quy ước chung

| Mục | Giá trị |
|-----|---------|
| Base path | `/api/v1` |
| Site Platform | prefix `/api/v1/platform/...` — operator nền tảng, không tenant/org |
| Site App (App) | prefix `/api/v1/app/...` — người dùng khách thuê |
| Auth | Bearer JWT (access token), trừ endpoint đánh dấu `[AllowAnonymous]` |
| Scope header | `X-Tenant-Id`, `X-Org-Id` — dùng để chuyển ngữ cảnh làm việc (IAM-FR-005) trên các request sau khi đăng nhập; không phải API riêng, middleware đọc header và đối chiếu với claim trong JWT (ADR `realm-scope-lock`) |
| Response | `BaseResponse<T>` — `code` (`{AssemblyName}:{5 chữ số}`), `error.message`, `data`, `traceId`, `timestamp`; wrap bởi `ApiResponseWrapperMiddleware` nên controller chỉ trả `Ok(result)` / lỗi qua exception hoặc `BadRequest/Unauthorized/Forbid/NotFound` |
| Naming | camelCase JSON |
| Pagination | **Chưa áp dụng** cho danh sách Users/Roles — endpoint trả toàn bộ `IReadOnlyCollection<T>` trong phạm vi actor (không `page`/`size`). Ghi nhận doc-debt: cần phân trang khi số user/role lớn |
| Phân biệt site | Mỗi API gắn đúng 1 realm qua base controller: `PlatformApiControllerBase` (operator) hoặc `AppApiControllerBase` (tenant). Gọi sai realm (token Platform gọi `/app/...` hoặc ngược lại) → **403** |
| Mô hình quyền | **Site Platform**: kiểm bằng `[Authorize(Policy = "<permission code>")]` ở controller/action — permission code đăng ký thành ASP.NET policy. **Site App**: controller chỉ yêu cầu đã đăng nhập đúng realm; RBAC (permission actor đang giữ) + role governance (cấp vai trò actor > cấp vai trò đích) được validate **bên trong command/query handler** (`IRoleGovernanceValidator`, `IPermissionProvider`) — do phạm vi actor (global / tenant / org) chỉ xác định được tại thời điểm xử lý, không tại thời điểm routing |
| Role governance | `Role.RoleLevel`: 1000 = Admin, 900 = TenantAdmin, 800 = OrgAdmin, 100 = Employee (mặc định). Actor chỉ thao tác (tạo/sửa/xoá/gán quyền) được vai trò hoặc người dùng có `RoleLevel` **thấp hơn** cấp của actor. Vai trò hệ thống (`IsSystemRole = true`: Admin, TenantAdmin, OrgAdmin) bất biến — không sửa/xoá/đổi permission |
| Permission wildcard | `*` hoặc `System.All` = full access, bỏ qua mọi kiểm ABAC (Admin bypass) |

## 2. Danh mục endpoint

| # | Method | Path | FR | Mô tả | Auth |
|---|--------|------|----|----|------|
| 1 | POST | `/platform/account/login` | IAM-FR-001 | Đăng nhập site Platform | AllowAnonymous |
| 2 | POST | `/platform/account/refresh` **[NEW]** | IAM-FR-004 | Làm mới phiên site Platform | AllowAnonymous |
| 3 | POST | `/platform/account/logout` | IAM-FR-003 | Đăng xuất site Platform | Bearer (Platform) |
| 4 | PUT | `/platform/account/password` | IAM-FR-006 | Đổi mật khẩu site Platform | Bearer (Platform) |
| 5 | GET | `/platform/account/catalog/tenants` | IAM-FR-002 | Danh mục tenant cho form đăng nhập | AllowAnonymous |
| 6 | GET | `/platform/account/catalog/tenants/{tenantId}/orgs` | IAM-FR-002 | Danh mục org của tenant cho form đăng nhập | AllowAnonymous |
| 7 | POST | `/app/account/login` | IAM-FR-002 | Đăng nhập site App qua tên miền | AllowAnonymous |
| 8 | POST | `/app/account/refresh` | IAM-FR-004 | Làm mới phiên site App | AllowAnonymous |
| 9 | POST | `/app/account/logout` | IAM-FR-003 | Đăng xuất site App | Bearer (App) |
| 10 | PUT | `/app/account/password` | IAM-FR-006, IAM-FR-007 | Đổi mật khẩu site App | Bearer (App) |
| 11 | PUT | `/app/account/profile` | IAM-FR-015 | Cập nhật hồ sơ cá nhân | Bearer (App) |
| 12 | GET | `/app/account/profile` | IAM-FR-014 | Xem hồ sơ cá nhân | Bearer (App) |
| 13 | POST | `/app/account/forgot-password` **[NEW]** | IAM-FR-008 | Gửi email đặt lại mật khẩu | AllowAnonymous |
| 14 | POST | `/app/account/reset-password` **[NEW]** | IAM-FR-009 | Đặt lại mật khẩu bằng token từ email | AllowAnonymous |
| 15 | GET | `/app/account/sessions` **[NEW]** | IAM-FR-010 | Phiên đăng nhập của chính mình (App) | Bearer (App) |
| 16 | DELETE | `/app/account/sessions/{sessionId}` **[NEW]** | IAM-FR-011 | Thu hồi một phiên của chính mình (App) | Bearer (App) |
| 17 | DELETE | `/app/account/sessions` **[NEW]** | IAM-FR-011 | Thu hồi mọi phiên trừ phiên hiện tại (App) | Bearer (App) |
| 18 | GET | `/platform/account/sessions` **[NEW]** | IAM-FR-010 | Phiên đăng nhập của chính mình (Platform) | Bearer (Platform) |
| 19 | DELETE | `/platform/account/sessions/{sessionId}` **[NEW]** | IAM-FR-011 | Thu hồi một phiên của chính mình (Platform) | Bearer (Platform) |
| 20 | DELETE | `/platform/account/sessions` **[NEW]** | IAM-FR-011 | Thu hồi mọi phiên trừ phiên hiện tại (Platform) | Bearer (Platform) |
| 21 | DELETE | `/platform/users/{id}/sessions` **[NEW]** | IAM-FR-012 | Buộc đăng xuất toàn bộ phiên của một user (Platform) | `Platform.User.Manage` |
| 22 | DELETE | `/app/users/{id}/sessions` **[NEW]** | IAM-FR-012 | Buộc đăng xuất toàn bộ phiên của một user (App) | `System.User.Manage` |
| 23 | GET | `/platform/users` | IAM-FR-017 | Danh sách người dùng nền tảng | `Platform.User.View` |
| 24 | GET | `/platform/users/{id}` | IAM-FR-018 | Chi tiết người dùng nền tảng | `Platform.User.View` |
| 25 | POST | `/platform/users` | IAM-FR-016 | Tạo người dùng nền tảng | `Platform.User.Create` |
| 26 | PUT | `/platform/users/{id}` | IAM-FR-019, IAM-FR-020 | Cập nhật người dùng nền tảng | `Platform.User.Update` |
| 27 | PUT | `/platform/users/{id}/lock` | — (BR-027) | Khoá/mở khoá tạm thời | `Platform.User.Update` |
| 28 | DELETE | `/platform/users/{id}` | IAM-FR-021 | Vô hiệu hoá người dùng nền tảng | `Platform.User.Delete` |
| 29 | GET | `/app/users` | IAM-FR-017 | Danh sách người dùng tenant/org | Bearer (App) |
| 30 | GET | `/app/users/{id}` | IAM-FR-018 | Chi tiết người dùng tenant/org | Bearer (App) |
| 31 | POST | `/app/users` | IAM-FR-016 | Tạo người dùng tenant/org | Bearer (App) |
| 32 | PUT | `/app/users/{id}` | IAM-FR-019, IAM-FR-020 | Cập nhật người dùng + vai trò | Bearer (App) |
| 33 | PUT | `/app/users/{id}/lock` | — (BR-027) | Khoá/mở khoá tạm thời | Bearer (App) |
| 34 | PUT | `/app/users/{userId}/scope` | IAM-FR-019 | Gán đơn vị tổ chức (OU) | Bearer (App) |
| 35 | DELETE | `/app/users/{id}` | IAM-FR-021 | Vô hiệu hoá người dùng tenant/org | Bearer (App) |
| 36 | GET | `/platform/roles` | IAM-FR-025 | Danh sách vai trò nền tảng | `Platform.Role.View` |
| 37 | GET | `/platform/roles/{id}` | IAM-FR-026 | Chi tiết vai trò nền tảng | `Platform.Role.View` |
| 38 | POST | `/platform/roles` | IAM-FR-024 | Tạo vai trò nền tảng | `Platform.Role.Create` |
| 39 | PUT | `/platform/roles/{id}` | IAM-FR-027 | Sửa vai trò nền tảng | `Platform.Role.Update` |
| 40 | PUT | `/platform/roles/{id}/permissions` | IAM-FR-029, IAM-FR-030, IAM-FR-031 | Đặt toàn bộ permission của vai trò | `Platform.Role.Update` |
| 41 | DELETE | `/platform/roles/{id}` | IAM-FR-028 | Xoá vai trò nền tảng | `Platform.Role.Delete` |
| 42 | GET | `/app/roles` | IAM-FR-025 | Danh sách vai trò tenant/org | Bearer (App) |
| 43 | GET | `/app/roles/{id}` | IAM-FR-026 | Chi tiết vai trò tenant/org | Bearer (App) |
| 44 | POST | `/app/roles` | IAM-FR-024 | Tạo vai trò tenant/org | Bearer (App) |
| 45 | PUT | `/app/roles/{id}` | IAM-FR-027 | Sửa vai trò tenant/org | Bearer (App) |
| 46 | PUT | `/app/roles/{id}/permissions` | IAM-FR-029, IAM-FR-030, IAM-FR-031 | Đặt toàn bộ permission của vai trò | Bearer (App) |
| 47 | PUT | `/app/roles/{id}/policies` | IAM-FR-032 | Đặt toàn bộ policy (ABAC) của vai trò | Bearer (App) |
| 48 | DELETE | `/app/roles/{id}` | IAM-FR-028 | Xoá vai trò tenant/org | Bearer (App) |
| 49 | GET | `/app/authorization/catalog` | IAM-FR-033 | Danh mục permission + policy (App) | Bearer (App) |
| 50 | GET | `/app/authorization/me` | IAM-FR-034 | Quyền của tôi (App) | Bearer (App) |
| 51 | GET | `/platform/authorization/catalog` | IAM-FR-033 | Danh mục permission + policy (Platform) | Bearer (Platform) |
| 52 | GET | `/platform/authorization/me` | IAM-FR-034 | Quyền của tôi (Platform) | Bearer (Platform) |
| 53 | GET | `/app/authorization/policies` | IAM-FR-035 | Danh sách chính sách phạm vi | Bearer (App) |
| 54 | GET | `/app/authorization/policies/{id}` | IAM-FR-036 | Chi tiết điều kiện một chính sách | Bearer (App) |
| 55 | GET | `/app/authorization/policies/operands` | IAM-FR-036 | Danh sách operand khả dụng | Bearer (App) |
| 56 | GET | `/app/authorization/policies/operators` | IAM-FR-036 | Danh sách operator khả dụng | Bearer (App) |
| 57 | GET | `/platform/authorization/policies` | IAM-FR-035 | Danh sách chính sách phạm vi (Platform) | `Platform.PolicyScope.View` |
| 58 | GET | `/platform/authorization/policies/{id}` | IAM-FR-036 | Chi tiết chính sách (Platform) | `Platform.PolicyScope.View` |
| 59 | GET | `/platform/authorization/policies/operands` | IAM-FR-036 | Operand khả dụng (Platform) | `Platform.PolicyScope.View` |
| 60 | GET | `/platform/authorization/policies/operators` | IAM-FR-036 | Operator khả dụng (Platform) | `Platform.PolicyScope.View` |

> Permission catalog (#49/#51), "quyền của tôi" (#50/#52) và quyền trong câu AC khi áp RBAC+ABAC (IAM-FR-039), áp dụng theo cây OU (IAM-FR-040), ghi nhận yêu cầu policy mới (IAM-FR-041) là hành vi hệ thống/nghiệp vụ xuyên suốt — không có endpoint HTTP riêng, không liệt kê lại ở bảng trên (trace ở §4).

## 3. Chi tiết endpoint

### 3.1. Account — Platform

---

#### `POST /api/v1/platform/account/login` — Đăng nhập site Platform

**FR:** IAM-FR-001 · **Auth:** `[AllowAnonymous]`

**Request body:**

```json
{ "userName": "admin", "password": "Secret@123" }
```

**Response 200:** `BaseResponse<LoginResponse>`

```json
{
  "code": "Platform:00000",
  "data": {
    "accessToken": "eyJhbGciOi...",
    "refreshToken": "",
    "userId": "f3a1..."
  }
}
```

> As-built: `PlatformLoginCommandHandler` hiện luôn trả `refreshToken: ""` (chưa phát hành refresh token thật). Khi #2 (`POST /platform/account/refresh`) được hiện thực, trường này sẽ trả refresh token thật — không đổi hình dạng response.

**Errors:** `98006` (thiếu input), `98001` (sai username/password), `98002` (tài khoản bị khoá), `98013` (user không phải tài khoản cấp Platform — `TenantId`/`OrgId` khác null)

---

#### `POST /api/v1/platform/account/refresh` — Làm mới phiên site Platform `[NEW]`

**FR:** IAM-FR-004 · **Auth:** `[AllowAnonymous]`

**Request body:**

```json
{ "refreshToken": "..." }
```

**Response 200:** `BaseResponse<LoginResponse>` (access token + refresh token mới)

**Errors:** `98005` (refresh token không hợp lệ/hết hạn), `98007` (phiên không còn hiệu lực — đã bị thu hồi)

> Thiết kế theo mẫu `AppRefreshTokenCommand`/`AppRefreshTokenCommandHandler` đã có cho site App — chỉ khác: không trả `tenantId`/`orgId` (Platform không có khái niệm này).

---

#### `POST /api/v1/platform/account/logout` — Đăng xuất site Platform

**FR:** IAM-FR-003 · **Auth:** Bearer (Platform)

Không có body. Thu hồi ngay phiên hiện tại (`LogoutCommand`).

**Response 200:** `BaseResponse` (không có data)

---

#### `PUT /api/v1/platform/account/password` — Đổi mật khẩu site Platform

**FR:** IAM-FR-006 · **Auth:** Bearer (Platform)

**Request body:**

```json
{ "currentPassword": "Old@123", "newPassword": "New@123" }
```

Xác minh mật khẩu hiện tại, chặn tái dùng mật khẩu cũ (IAM-BR-017), sau khi đổi **thu hồi mọi phiên khác** (IAM-BR-012). Hoạt động được ngay cả khi tenant/tổ chức đang bị khoá ghi (không áp dụng cho site Platform nhưng giữ cùng hành vi).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `98009` (đổi mật khẩu thất bại — sai mật khẩu hiện tại hoặc mật khẩu mới không hợp lệ)

---

#### `GET /api/v1/platform/account/catalog/tenants` — Danh mục tenant cho đăng nhập

**FR:** IAM-FR-002 (hỗ trợ) · **Auth:** `[AllowAnonymous]`

**Response 200:** `BaseResponse<LoginCatalogItem[]>`

```json
{ "data": [ { "id": "t1-...", "code": "ACME", "name": "Acme Corp" } ] }
```

---

#### `GET /api/v1/platform/account/catalog/tenants/{tenantId}/orgs` — Danh mục org theo tenant

**FR:** IAM-FR-002 (hỗ trợ) · **Auth:** `[AllowAnonymous]`

**Response 200:** `BaseResponse<LoginCatalogItem[]>` — cùng hình dạng trên

**Errors:** `98003` (tenant không tồn tại hoặc ngừng hoạt động)

---

### 3.2. Account — App

---

#### `POST /api/v1/app/account/login` — Đăng nhập site App qua tên miền

**FR:** IAM-FR-002 · **Auth:** `[AllowAnonymous]`

Tenant/Org được hệ thống tự nhận diện theo tên miền truy cập (`ITenantDomainLookup`) — không gửi trong body.

**Request body:**

```json
{ "userName": "nguyenvana", "password": "Secret@123" }
```

**Response 200:** `BaseResponse<AppLoginResult>`

```json
{
  "data": {
    "accessToken": "eyJhbGciOi...",
    "refreshToken": "dGhpcyBpcyBhIHJlZnJlc2g...",
    "userId": "u1-...",
    "tenantId": "t1-...",
    "orgId": "o1-..."
  }
}
```

**Errors:** `98006` (thiếu input), `98001` (sai username/password), `98002` (tài khoản bị khoá), `98003`/`98004` (tenant/org không khả dụng), `98014`/`98015` (tenant/org bị khoá đọc-ghi), `98016`/`98017` (không xác định được tenant/org từ tên miền)

---

#### `POST /api/v1/app/account/refresh` — Làm mới phiên site App

**FR:** IAM-FR-004 · **Auth:** `[AllowAnonymous]`, `[AllowWhenReadOnly]` (chạy được cả khi tenant đang khoá đọc-ghi)

**Request body:**

```json
{ "refreshToken": "..." }
```

**Response 200:** `BaseResponse<AppLoginResult>` — cùng hình dạng login

**Errors:** `98005`, `98007`

---

#### `POST /api/v1/app/account/logout` — Đăng xuất site App

**FR:** IAM-FR-003 · **Auth:** Bearer (App), `[AllowWhenReadOnly]`

**Response 200:** `BaseResponse` (không có data)

---

#### `PUT /api/v1/app/account/password` — Đổi mật khẩu site App

**FR:** IAM-FR-006, IAM-FR-007 · **Auth:** Bearer (App), `[AllowWhenReadOnly]`

**Request body:** giống `PUT /platform/account/password`

**Response 200:** `BaseResponse` (không có data)

**Errors:** `98009`

> IAM-FR-007 (buộc đổi mật khẩu khi hết hạn định kỳ) là hành vi kiểm tra ở middleware/claim, không phải endpoint riêng — khi phát hiện mật khẩu quá hạn, các API khác (trừ chính endpoint này) trả `403` kèm mã lỗi chuyên biệt (TBD, xem §5).

---

#### `GET /api/v1/app/account/profile` — Xem hồ sơ cá nhân

**FR:** IAM-FR-014 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<object>`

```json
{ "data": { "userName": "nguyenvana", "email": "a@acme.vn", "phoneNumber": "0901xxxxxx", "permissions": ["Org.View", "..."] } }
```

> As-built (`session.ts` phía frontend): response của `/me` gồm `account` (userName, email, phoneNumber) và `permissions` (mảng code) — dùng chung cho cả "xem hồ sơ" và "làm mới quyền" sau khi vai trò bị đổi mà chưa đăng nhập lại.

---

#### `PUT /api/v1/app/account/profile` — Cập nhật hồ sơ cá nhân

**FR:** IAM-FR-015 · **Auth:** Bearer (App)

**Request body:**

```json
{ "email": "a@acme.vn", "phoneNumber": "0901xxxxxx" }
```

Chỉ sửa được `email`, `phoneNumber` — không sửa `userName`.

**Response 200:** `BaseResponse` (không có data)

**Errors:** `98010` (cập nhật hồ sơ thất bại)

---

#### `POST /api/v1/app/account/forgot-password` — Quên mật khẩu `[NEW]`

**FR:** IAM-FR-008 · **Auth:** `[AllowAnonymous]`

**Request body:**

```json
{ "email": "a@acme.vn" }
```

**Response 200:** `BaseResponse` (không có data) — **luôn trả 200** dù email tồn tại hay không, để không tiết lộ email có trong hệ thống (IAM-FR-008).

> As-built: `ForgotPasswordCommand`/`ForgotPasswordCommandHandler` đã có trong `Platform.Modules.Account` (sinh token qua `UserManager.GeneratePasswordResetTokenAsync` + gửi email qua `IEmailSender.SendPasswordResetEmailAsync`) — chưa có route controller. Việc cần làm: thêm action `POST forgot-password` dispatch command này.

---

#### `POST /api/v1/app/account/reset-password` — Đặt lại mật khẩu `[NEW]`

**FR:** IAM-FR-009 · **Auth:** `[AllowAnonymous]`

**Request body:**

```json
{ "email": "a@acme.vn", "token": "CfDJ8...", "newPassword": "New@123" }
```

Chặn tái dùng mật khẩu cũ (IAM-BR-017); đặt lại thành công thì **thu hồi mọi phiên hiện có** của tài khoản (IAM-BR-012).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `98011` (token không hợp lệ/hết hạn hoặc không tìm thấy email), `98012` (đặt lại mật khẩu thất bại — ví dụ không đạt policy độ phức tạp)

> As-built: `ResetPasswordCommand`/`ResetPasswordCommandHandler` đã có, ném `BusinessException(AccountErrorCode.ResetPasswordInvalid | ResetPasswordFailed)`. Việc cần làm: thêm route controller + bổ sung bước thu hồi session khác (hiện handler chỉ gọi `UserManager.ResetPasswordAsync`, chưa thu hồi session — doc-debt).

---

### 3.3. Session Management `[NEW — toàn bộ nhóm]`

Chưa có bảng lưu phiên (refresh token / device / thời điểm) tách biệt trong code hiện tại — các API dưới đây giả định bổ sung entity `UserSession` (refresh token hash, device info, issued/last-seen, revoked-at) khi hiện thực. Response mẫu dùng tên trường đề xuất, cần SA/Dev xác nhận khi thiết kế bảng.

---

#### `GET /api/v1/app/account/sessions` — Phiên của chính mình (App)

**FR:** IAM-FR-010 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<SessionDto[]>`

```json
{
  "data": [
    {
      "sessionId": "s1-...",
      "device": "Chrome 131 trên Windows",
      "ipAddress": "203.0.113.10",
      "createdAt": "2026-12-01T08:00:00Z",
      "lastActiveAt": "2026-12-05T09:30:00Z",
      "isCurrent": true
    }
  ]
}
```

---

#### `DELETE /api/v1/app/account/sessions/{sessionId}` — Thu hồi một phiên của chính mình

**FR:** IAM-FR-011 · **Auth:** Bearer (App)

Không có body. Chỉ thu hồi được phiên thuộc về chính mình.

**Response 200:** `BaseResponse` (không có data)

**Errors:** `98007` (phiên không tồn tại, không thuộc về mình, hoặc đã bị thu hồi)

---

#### `DELETE /api/v1/app/account/sessions` — Thu hồi mọi phiên trừ phiên hiện tại

**FR:** IAM-FR-011 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse` (không có data)

---

#### `GET /api/v1/platform/account/sessions`, `DELETE /api/v1/platform/account/sessions/{sessionId}`, `DELETE /api/v1/platform/account/sessions`

Giống hệt nhóm App ở trên, đổi auth sang Bearer (Platform). **FR:** IAM-FR-010, IAM-FR-011.

---

#### `DELETE /api/v1/platform/users/{id}/sessions` — Quản trị buộc đăng xuất (Platform)

**FR:** IAM-FR-012 · **Auth:** `Platform.User.Manage`

Chấm dứt **toàn bộ** phiên đăng nhập của tài khoản đích. Kiểm phạm vi quản lý trước khi thực hiện (actor phải quản lý được user đích theo role governance).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `404` (user không tồn tại)

---

#### `DELETE /api/v1/app/users/{id}/sessions` — Quản trị buộc đăng xuất (App)

**FR:** IAM-FR-012 · **Auth:** `System.User.Manage` (RBAC) + role governance trong handler

Cùng hành vi, kiểm thêm phạm vi quản lý: TenantAdmin chỉ buộc được user trong tenant mình (và tenant con nếu có quyền — doc-debt #1/#3 ở `docs/iam/README.md`), OrgAdmin chỉ trong org mình.

**Response 200:** `BaseResponse` (không có data)

> Giới hạn số phiên đồng thời (IAM-FR-013) là hành vi tự động lúc đăng nhập (đóng phiên cũ nhất khi vượt ngưỡng cấu hình) — không có endpoint, không nằm trong nhóm này.

---

### 3.4. Users — Platform

As-built: `PlatformUsersController` dùng `IPlatformUserAdminService` (không qua CQRS dispatcher như site App).

---

#### `GET /api/v1/platform/users` — Danh sách người dùng nền tảng

**FR:** IAM-FR-017 · **Auth:** `Platform.User.View`

**Query params:** `search` (string, optional — lọc theo username/email)

**Response 200:** `BaseResponse<PlatformUserDto[]>` — toàn bộ user thuộc phạm vi Platform (không phân trang)

---

#### `GET /api/v1/platform/users/{id}` — Chi tiết người dùng nền tảng

**FR:** IAM-FR-018 · **Auth:** `Platform.User.View`

**Errors:** `404`

---

#### `POST /api/v1/platform/users` — Tạo người dùng nền tảng

**FR:** IAM-FR-016 · **Auth:** `Platform.User.Create`

**Request body:**

```json
{
  "username": "op01",
  "email": "op01@platform.vn",
  "password": "Secret@123",
  "phoneNumber": "0901xxxxxx",
  "displayName": "Operator 01",
  "roleIds": ["role-1-..."]
}
```

Kiểm role governance trước khi tạo (IAM-BR-028): mọi `roleIds` phải có `RoleLevel` thấp hơn actor.

**Response 200:** `BaseResponse<CreateUserResponse>` — `{ "userId": "..." }`

**Errors:** `409` (username/email trùng), `401` (gán vai trò cấp cao hơn actor)

---

#### `PUT /api/v1/platform/users/{id}` — Cập nhật người dùng nền tảng

**FR:** IAM-FR-019, IAM-FR-020 · **Auth:** `Platform.User.Update`

**Request body:** cùng field tạo (trừ `password` optional) + vai trò (`roleIds`)

**Response 200:** `BaseResponse` (không có data)

**Errors:** `404`, `401` (ngoài phạm vi quản lý hoặc vai trò mới ≥ cấp actor)

---

#### `PUT /api/v1/platform/users/{id}/lock` — Khoá/mở khoá tạm thời

**Auth:** `Platform.User.Update`

**Request body:** `{ "isLocked": true }`

**Response 200:** `BaseResponse<PlatformUserDto>` (user sau khi khoá/mở khoá)

---

#### `DELETE /api/v1/platform/users/{id}` — Vô hiệu hoá người dùng nền tảng

**FR:** IAM-FR-021 · **Auth:** `Platform.User.Delete`

Vô hiệu hoá (xoá mềm), không xoá cứng (IAM-BR-027).

**Response 200:** `BaseResponse` (không có data)

---

### 3.5. Users — App

As-built: `AppIdentityUsersController` dùng CQRS dispatcher (`CreateUserCommand`, `UpdateUserAccountCommand`, `UpdateUserCommand` cho lock, `DeleteUserCommand`).

---

#### `GET /api/v1/app/users` — Danh sách người dùng tenant/org

**FR:** IAM-FR-017 · **Auth:** Bearer (App) — phạm vi tự lọc theo actor (global thấy mọi tenant; TenantAdmin thấy tenant mình; OrgAdmin thấy org mình)

**Response 200:** `BaseResponse<UserSummaryDto[]>`

```json
{
  "data": [
    {
      "userId": "u1-...",
      "username": "nguyenvana",
      "email": "a@acme.vn",
      "phoneNumber": "0901xxxxxx",
      "displayName": "Nguyễn Văn A",
      "isLocked": false,
      "roles": ["OrgAdmin"],
      "roleIds": ["role-1-..."]
    }
  ]
}
```

---

#### `GET /api/v1/app/users/{id}` — Chi tiết người dùng tenant/org

**FR:** IAM-FR-018 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<UserDetailDto>` (bổ sung toàn bộ vai trò, phạm vi tenant/org, đơn vị tổ chức so với summary)

**Errors:** `404`

---

#### `POST /api/v1/app/users` — Tạo người dùng tenant/org

**FR:** IAM-FR-016 · **Auth:** Bearer (App)

**Request body:** `IdentityUserCreateWrite`

```json
{
  "username": "nguyenvana",
  "email": "a@acme.vn",
  "password": "Secret@123",
  "phoneNumber": "0901xxxxxx",
  "displayName": "Nguyễn Văn A",
  "roleIds": ["role-1-..."]
}
```

**Response 200:** `BaseResponse<CreateUserResponse>`

**Errors:** `401` (role governance), `409` (trùng username/email)

---

#### `PUT /api/v1/app/users/{id}` — Cập nhật người dùng + vai trò

**FR:** IAM-FR-019, IAM-FR-020 · **Auth:** Bearer (App)

**Request body:** `IdentityUserUpdateWrite` — dispatch `UpdateUserAccountCommand`

```json
{
  "username": "nguyenvana",
  "email": "a@acme.vn",
  "phoneNumber": "0901xxxxxx",
  "displayName": "Nguyễn Văn A",
  "password": null,
  "isLocked": false,
  "roleIds": ["role-1-...", "role-2-..."]
}
```

`password: null` nghĩa là giữ nguyên mật khẩu. Kiểm role governance cho mọi `roleIds` thêm mới (IAM-BR-028).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `404`, `401`

---

#### `PUT /api/v1/app/users/{id}/lock` — Khoá/mở khoá tạm thời

**Auth:** Bearer (App) — dispatch `UpdateUserCommand { IsLocked }`

**Request body:** `{ "isLocked": true }`

**Response 200:** `BaseResponse` (không có data)

**Errors:** `401` (ngoài phạm vi quản lý hoặc user đích cấp ≥ actor)

---

#### `PUT /api/v1/app/users/{userId}/scope` — Gán đơn vị tổ chức (OU)

**FR:** IAM-FR-019 (đơn vị tổ chức) · **Auth:** Bearer (App) — yêu cầu `IUserOrgScopeAdminService` đã đăng ký (module OrgStructure)

**Request body:** `{ "organizationalUnitId": "ou-1-..." }` (null = gỡ khỏi OU)

**Response 200:** `BaseResponse<object>` (bản ghi scope sau khi cập nhật)

**Errors:** `400` (module OrgStructure chưa bật — `IUserOrgScopeAdminService` null, xem doc-debt #4)

---

#### `DELETE /api/v1/app/users/{id}` — Vô hiệu hoá người dùng tenant/org

**FR:** IAM-FR-021 · **Auth:** Bearer (App) — dispatch `DeleteUserCommand`

Vô hiệu hoá (xoá mềm), không xoá cứng (IAM-BR-027).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `401` (ngoài phạm vi quản lý hoặc user đích cấp ≥ actor)

---

### 3.6. Roles — Platform

---

#### `GET /api/v1/platform/roles` — Danh sách vai trò nền tảng

**FR:** IAM-FR-025 · **Auth:** `Platform.Role.View` (class-level — áp cho mọi action trừ khi override)

**Response 200:** `BaseResponse<RoleSummaryDto[]>`

```json
{
  "data": [
    {
      "roleId": "role-1-...",
      "name": "TENANT_ADMIN",
      "displayName": "Quản trị khách thuê",
      "roleLevel": 900,
      "isSystemRole": true,
      "isActive": true,
      "permissions": ["Org.View", "Org.Manage", "..."],
      "policies": ["SAME_TENANT"]
    }
  ]
}
```

---

#### `GET /api/v1/platform/roles/{id}` — Chi tiết vai trò nền tảng

**FR:** IAM-FR-026 · **Auth:** `Platform.Role.View`

**Response 200:** `BaseResponse<RoleDetailDto>` — cùng field summary (không mảng lồng thêm)

**Errors:** `404`

---

#### `POST /api/v1/platform/roles` — Tạo vai trò nền tảng

**FR:** IAM-FR-024 · **Auth:** `Platform.Role.Create`

**Request body:**

```json
{ "name": "REGION_MANAGER", "displayName": "Quản lý khu vực", "roleLevel": 500, "isActive": true }
```

`roleLevel` phải thấp hơn cấp actor (IAM-BR-033).

**Response 200:** `BaseResponse<CreateRoleResponse>` — `{ "roleId": "..." }`

**Errors:** `401` (roleLevel ≥ cấp actor), `409` (trùng name)

---

#### `PUT /api/v1/platform/roles/{id}` — Sửa vai trò nền tảng

**FR:** IAM-FR-027 · **Auth:** `Platform.Role.Update`

**Request body:** cùng field tạo

Vai trò hệ thống (`IsSystemRole = true`) không sửa được (IAM-BR-031).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `404`, `401` (vai trò hệ thống, hoặc ngoài phạm vi governance)

---

#### `PUT /api/v1/platform/roles/{id}/permissions` — Đặt toàn bộ permission của vai trò

**FR:** IAM-FR-029, IAM-FR-030, IAM-FR-031 · **Auth:** `Platform.Role.Update`

**Request body:**

```json
{ "permissions": ["Org.View", "Org.Manage", "Platform.User.View"] }
```

Thay **toàn bộ** danh sách permission bằng danh sách gửi lên (gán + bỏ cùng lúc) — không có endpoint thêm/bỏ từng permission riêng lẻ; client tự tính diff rồi gửi danh sách đầy đủ. Mỗi permission **thêm mới** phải nằm trong tập permission actor đang giữ (IAM-BR-038, chặn leo thang); permission bỏ ra không bị kiểm điều kiện này. Vai trò hệ thống không sửa được.

**Response 200:** `BaseResponse` (không có data)

**Errors:** `401` (vai trò hệ thống, hoặc gán permission actor không có, hoặc ngoài phạm vi governance)

---

#### `DELETE /api/v1/platform/roles/{id}` — Xoá vai trò nền tảng

**FR:** IAM-FR-028 · **Auth:** `Platform.Role.Delete`

Vai trò hệ thống không xoá được; vai trò còn người dùng gán cũng bị chặn.

**Response 200:** `BaseResponse` (không có data)

**Errors:** `401` (vai trò hệ thống hoặc ngoài governance), `409` (vai trò còn user đang dùng)

---

### 3.7. Roles — App

Cùng route pattern với Platform (`/app/roles`), khác: không `[Authorize(Policy=...)]` ở controller — RBAC + role governance kiểm trong handler (`SetRolePermissionsCommandHandler`, `AssignPolicyToRoleCommandHandler`, `DeleteRoleCommandHandler`…).

---

#### `GET /api/v1/app/roles`, `GET /api/v1/app/roles/{id}` — Danh sách / chi tiết

**FR:** IAM-FR-025, IAM-FR-026 · **Auth:** Bearer (App)

Cùng hình dạng response Platform ở §3.6.

---

#### `POST /api/v1/app/roles` — Tạo vai trò tenant/org

**FR:** IAM-FR-024 · **Auth:** Bearer (App)

**Request body:** cùng `PlatformRolesController.Create`. Role governance kiểm trong handler thay vì policy attribute.

**Response 200:** `BaseResponse<CreateRoleResponse>`

---

#### `PUT /api/v1/app/roles/{id}` — Sửa vai trò tenant/org

**FR:** IAM-FR-027 · **Auth:** Bearer (App)

---

#### `PUT /api/v1/app/roles/{id}/permissions` — Đặt toàn bộ permission

**FR:** IAM-FR-029, IAM-FR-030, IAM-FR-031 · **Auth:** Bearer (App) — cùng ngữ nghĩa "full replace" như Platform

---

#### `PUT /api/v1/app/roles/{id}/policies` — Đặt toàn bộ policy (ABAC) của vai trò

**FR:** IAM-FR-032 · **Auth:** Bearer (App)

**Request body:**

```json
{ "policies": ["SAME_ORG", "WITHIN_OU_SUBTREE"] }
```

Thay toàn bộ danh sách policy code của vai trò — **controller tự tính diff** (so danh sách hiện có với danh sách gửi lên) rồi dispatch `AssignPolicyToRoleCommand` / `RemovePolicyFromRoleCommand` tương ứng cho từng policy (không có endpoint POST/DELETE policy đơn lẻ ở tầng HTTP). Policy gán mới phải nằm trong tập policy actor đang giữ (wildcard actor bỏ qua điều kiện này — IAM-BR-038 chiều ngược: Admin không giữ policy vẫn gán được). Gỡ policy bị chặn nếu khiến vai trò vượt rộng hơn phạm vi actor (IAM-BR-038).

**Response 200:** `BaseResponse` (không có data)

**Errors:** `401` (vai trò hệ thống; actor không giữ policy đang gán; gỡ policy làm nới rộng phạm vi vượt actor)

---

#### `DELETE /api/v1/app/roles/{id}` — Xoá vai trò tenant/org

**FR:** IAM-FR-028 · **Auth:** Bearer (App)

---

### 3.8. Authorization Catalog

---

#### `GET /api/v1/app/authorization/catalog` — Danh mục permission + policy (App)

**FR:** IAM-FR-033 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<object>`

```json
{
  "data": {
    "permissions": [
      { "code": "Org.View", "module": "Orgs", "group": "Tổ chức", "displayName": "Xem phạm vi tổ chức" }
    ],
    "policies": [
      { "code": "SAME_TENANT", "name": "Cùng khách thuê", "isSystemPolicy": true }
    ]
  }
}
```

Chỉ gồm permission dùng cho catalog vai trò tầng App (loại bỏ permission chỉ dành riêng Platform — `PermissionCatalog.ForAppRoleCatalog`).

---

#### `GET /api/v1/app/authorization/me` — Quyền của tôi (App)

**FR:** IAM-FR-034 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<string[]>` — mảng permission code đã hợp nhất từ mọi vai trò của actor. Actor có permission wildcard (`*`/`System.All`) nhận **toàn bộ** permission trong catalog (chỉ báo toàn quyền, không giới hạn phạm vi — IAM-BR-031).

```json
{ "data": ["Org.View", "Org.Manage", "Platform.User.View"] }
```

---

#### `GET /api/v1/platform/authorization/catalog`, `GET /api/v1/platform/authorization/me`

Cùng hình dạng trên, **Auth:** Bearer (Platform). Catalog lọc theo `PermissionCatalog.ForPlatformRoleCatalog` (chỉ permission module = `Platform`).

---

### 3.9. Policies (chính sách phạm vi dữ liệu — ABAC)

> Theo quyết định nghiệp vụ (IAM-FR-035, IAM-FR-041), quản trị viên **chỉ được chọn/gán** 7 chính sách chuẩn đã seed sẵn — không tự tạo chính sách mới qua UI. As-built: controller hiện có đủ `POST`/`PUT`/`DELETE` (CRUD policy) — các thao tác này tồn tại trong code cho mục đích vận hành/migration, **không hiển thị trên UI quản trị** theo quyết định hiện tại. Ghi nhận doc-debt: cần ADR/DEC xác nhận có khoá endpoint CRUD bằng permission riêng (ví dụ chỉ Admin cấp cao nhất) hay chỉ ẩn ở UI.

---

#### `GET /api/v1/app/authorization/policies` — Danh sách chính sách phạm vi

**FR:** IAM-FR-035 · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<AuthorizationPolicyDto[]>`

```json
{
  "data": [
    {
      "id": "p1-...",
      "code": "SAME_TENANT",
      "name": "Cùng khách thuê",
      "resourceType": null,
      "action": null,
      "isSystemPolicy": true,
      "isInUse": true,
      "rules": [
        { "id": "r1-...", "order": 1, "leftOperand": "resource.TenantId", "operator": "Equals", "rightOperand": "user.TenantId" }
      ]
    }
  ]
}
```

`isInUse`: đang được ít nhất một vai trò gán (phục vụ danh sách chọn ở §3.7 "vai trò nào đang dùng").

---

#### `GET /api/v1/app/authorization/policies/{id}` — Chi tiết điều kiện một chính sách

**FR:** IAM-FR-036 · **Auth:** Bearer (App)

> As-built: tham số định danh là `{id}` (GUID nội bộ của policy), **không phải** `{code}`. Client lấy `id` từ kết quả danh sách ở trên.

**Response 200:** `BaseResponse<AuthorizationPolicyDto>` — cùng hình dạng một phần tử ở trên. Các `rules` kết hợp theo **OR** (thoả một rule là đủ — IAM-BR-043).

**Errors:** `404`

---

#### `GET /api/v1/app/authorization/policies/operands` — Operand khả dụng

**FR:** IAM-FR-036 (hỗ trợ) · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<AuthorizationOperandDto[]>`

```json
{ "data": [ { "path": "resource.TenantId", "source": "Resource", "kind": "Scalar", "valueType": "Guid" } ] }
```

---

#### `GET /api/v1/app/authorization/policies/operators` — Operator khả dụng

**FR:** IAM-FR-036 (hỗ trợ) · **Auth:** Bearer (App)

**Response 200:** `BaseResponse<string[]>`

```json
{ "data": ["Equals", "NotEquals", "StartsWith", "<", "<=", ">", ">=", "In"] }
```

`StartsWith` dùng cho IAM-FR-040 (phạm vi theo cây OU — `WithinOuSubtree` so khớp path prefix).

---

#### `GET /api/v1/platform/authorization/policies`, `/{id}`, `/operands`, `/operators`

Cùng hình dạng trên, **Auth:** `Platform.PolicyScope.View`.

---

## 4. Truy vết (FR → API)

| FR | Mô tả ngắn | Endpoint |
|----|------------|----------|
| IAM-FR-001 | Đăng nhập Platform | `POST /platform/account/login` |
| IAM-FR-002 | Đăng nhập App qua tên miền | `POST /app/account/login`, `GET /platform/account/catalog/tenants(/orgs)` |
| IAM-FR-003 | Đăng xuất | `POST /platform\|app/account/logout` |
| IAM-FR-004 | Làm mới phiên | `POST /platform\|app/account/refresh` |
| IAM-FR-005 | Chuyển ngữ cảnh làm việc | Header `X-Tenant-Id`/`X-Org-Id` trên mọi request (không endpoint riêng) |
| IAM-FR-006 | Đổi mật khẩu | `PUT /platform\|app/account/password` |
| IAM-FR-007 | Buộc đổi mật khẩu định kỳ | Middleware chặn request khác (TBD mã lỗi) |
| IAM-FR-008 | Quên mật khẩu | `POST /app/account/forgot-password` |
| IAM-FR-009 | Đặt lại mật khẩu | `POST /app/account/reset-password` |
| IAM-FR-010 | Xem phiên của tôi | `GET /platform\|app/account/sessions` |
| IAM-FR-011 | Đăng xuất từ xa một phiên | `DELETE /platform\|app/account/sessions(/{id})` |
| IAM-FR-012 | Admin buộc đăng xuất | `DELETE /platform\|app/users/{id}/sessions` |
| IAM-FR-013 | Giới hạn phiên đồng thời | Hành vi tự động lúc login — không endpoint |
| IAM-FR-014 | Xem hồ sơ cá nhân | `GET /app/account/profile` |
| IAM-FR-015 | Cập nhật hồ sơ cá nhân | `PUT /app/account/profile` |
| IAM-FR-016 | Tạo người dùng | `POST /platform\|app/users` |
| IAM-FR-017 | Danh sách người dùng | `GET /platform\|app/users` |
| IAM-FR-018 | Chi tiết người dùng | `GET /platform\|app/users/{id}` |
| IAM-FR-019 | Cập nhật thông tin người dùng | `PUT /platform\|app/users/{id}`, `PUT /app/users/{userId}/scope` |
| IAM-FR-020 | Cập nhật vai trò của người dùng | `PUT /platform\|app/users/{id}` (field `roleIds`) |
| IAM-FR-021 | Vô hiệu hoá người dùng | `DELETE /platform\|app/users/{id}` |
| IAM-FR-022 | Provisioning TenantAdmin | Hệ thống — kích hoạt bởi tạo tenant (module Tenants), không endpoint IAM |
| IAM-FR-023 | Provisioning OrgAdmin | Hệ thống — kích hoạt bởi tạo org (module Orgs), không endpoint IAM |
| IAM-FR-024 | Tạo vai trò | `POST /platform\|app/roles` |
| IAM-FR-025 | Danh sách vai trò | `GET /platform\|app/roles` |
| IAM-FR-026 | Chi tiết vai trò | `GET /platform\|app/roles/{id}` |
| IAM-FR-027 | Cập nhật vai trò | `PUT /platform\|app/roles/{id}` |
| IAM-FR-028 | Xoá vai trò | `DELETE /platform\|app/roles/{id}` |
| IAM-FR-029 | Gán permission | `PUT /platform\|app/roles/{id}/permissions` (full replace) |
| IAM-FR-030 | Bỏ permission | `PUT /platform\|app/roles/{id}/permissions` (full replace) |
| IAM-FR-031 | Đặt toàn bộ permission | `PUT /platform\|app/roles/{id}/permissions` |
| IAM-FR-032 | Gán/bỏ policy | `PUT /app/roles/{id}/policies` |
| IAM-FR-033 | Permission catalog | `GET /platform\|app/authorization/catalog` |
| IAM-FR-034 | Quyền của tôi | `GET /platform\|app/authorization/me` |
| IAM-FR-035 | Danh sách policy chuẩn | `GET /platform\|app/authorization/policies` |
| IAM-FR-036 | Chi tiết điều kiện policy | `GET /platform\|app/authorization/policies/{id}(/operands,/operators)` |
| IAM-FR-037 | Auto-stamp phạm vi khi tạo | Hành vi hệ thống xuyên module — không endpoint IAM |
| IAM-FR-038 | Chặn đổi phạm vi khi sửa | Hành vi hệ thống xuyên module — không endpoint IAM |
| IAM-FR-039 | RBAC AND ABAC | `IAuthorizationEngine` — áp dụng trong mọi API có kiểm quyền, không riêng IAM |
| IAM-FR-040 | Phạm vi theo cây OU | Operator `StartsWith` ở `GET /authorization/policies/operators`; policy `WITHIN_OU_SUBTREE` |
| IAM-FR-041 | Ghi nhận yêu cầu policy mới | Quy trình ngoài hệ thống (liên hệ dev) — không endpoint |

## 5. Error codes

**IAM error code block: TBD.** `Platform.Modules.Account` đã có `AccountErrorCode` (họ **980xx**, đủ cho đăng nhập/phiên/mật khẩu). `Platform.Modules.IdentityAdmin` (users/roles/policies) **chưa có** `IErrorCode` riêng — lỗi governance/validate hiện ném `UnauthorizedAccessException`/`InvalidOperationException` chung, qua `ApiResponseWrapperMiddleware` thành mã chung `99401`/`99400` (không phân biệt được loại lỗi bằng `code`, chỉ bằng `error.message` tiếng Anh). Đề xuất bổ sung `IdentityAdminErrorCode` (họ 5 chữ số còn trống, ví dụ `985xx`) khi hiện thực các API `[NEW]` ở §2 — **chờ quyết định SA/Dev**, ghi nhận doc-debt.

### 5.1. `AccountErrorCode` (họ 980xx — đã có trong code)

| Code | Tên | Mô tả | HTTP gợi ý |
|------|-----|-------|------|
| `98001` | `InvalidCredentials` | Sai tên đăng nhập hoặc mật khẩu | 401 |
| `98002` | `AccountLocked` | Tài khoản đang bị khoá (lockout) | 401 |
| `98003` | `TenantUnavailable` | Tenant không tồn tại hoặc ngừng hoạt động | 404 |
| `98004` | `OrgUnavailable` | Org không tồn tại hoặc ngừng hoạt động | 404 |
| `98005` | `RefreshTokenInvalid` | Refresh token không hợp lệ/hết hạn | 401 |
| `98006` | `LoginInputRequired` | Thiếu username hoặc password | 400 |
| `98007` | `SessionInvalid` | Phiên không hợp lệ/đã bị thu hồi/không thuộc về actor | 401 |
| `98008` | `UserNotFound` | Không tìm thấy người dùng | 404 |
| `98009` | `ChangePasswordFailed` | Đổi mật khẩu thất bại | 422 |
| `98010` | `UpdateProfileFailed` | Cập nhật hồ sơ thất bại | 422 |
| `98011` | `ResetPasswordInvalid` | Token đặt lại mật khẩu không hợp lệ hoặc email không tồn tại | 400 |
| `98012` | `ResetPasswordFailed` | Đặt lại mật khẩu thất bại (không đạt policy mật khẩu) | 422 |
| `98013` | `NotPlatformAccount` | Tài khoản không phải cấp Platform (có `TenantId`/`OrgId`) | 403 |
| `98014` | `TenantLocked` | Tenant đang khoá đọc-ghi | 403 |
| `98015` | `OrgLocked` | Org đang khoá đọc-ghi | 403 |
| `98016` | `LoginTenantRequired` | Không xác định được tenant từ tên miền | 400 |
| `98017` | `LoginOrgRequired` | Không xác định được org từ tên miền | 400 |

### 5.2. Mã chung (`BaseErrorCode`, dùng khi không có mã nghiệp vụ riêng)

| Code | Mô tả | HTTP |
|------|-------|------|
| `99400` | Bad Request chung | 400 |
| `99401` | Unauthorized chung (bao gồm lỗi role governance của IdentityAdmin hiện tại) | 401 |
| `99403` | Forbidden chung (bao gồm sai realm, §1) | 403 |
| `99404` | Not Found chung | 404 |
| `99409` | Conflict chung | 409 |
| `99422` | Unprocessable Entity chung | 422 |

### 5.3. Mã đề xuất cho nhóm `[NEW]` (chưa chốt — xem TBD trên)

| Tình huống | Code đề xuất tạm | Ghi chú |
|------------|------------------|---------|
| Buộc đổi mật khẩu định kỳ (IAM-FR-007) chặn request khác | — | Cần 1 mã riêng để FE phân biệt với lỗi 401 thường, chuyển hướng sang màn đổi mật khẩu |
| Quá số phiên đồng thời, đóng phiên cũ (IAM-FR-013) | — | Không phải lỗi trả về client — chỉ ghi log/audit |
| Policy CRUD bị chặn theo quyết định nghiệp vụ (nếu khoá cứng, §3.9) | — | Nếu quyết định dùng permission riêng, dùng `99403` sẵn có là đủ, không cần mã mới |
