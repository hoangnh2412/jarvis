# 07-review-backend — Review backend Setting 3 phạm vi

> **WF-002** · step `07-review-backend` · owner `backend-developer`
> Skill: `minipower-review-backend-developer-dotnet`

## Phạm vi review

15 file thay đổi (bước 03 + 05): entity, scope, manager, permissions, controller, error codes, models, tests.

## Checklist

### 1. Correctness — Fallback chain

`GetWithFallbackAsync` (SettingManager.cs:386–413): Org → Tenant → Platform → null. ✅ Thứ tự đúng.

`ResolveFallbackValue` (SettingManager.cs:416–428): cho form display, Tenant → Platform → DefaultValue. ✅ Nhất quán với `GetWithFallbackAsync`.

`GetFormAsync` (SettingManager.cs:102–148): load persisted ở scope hiện tại, rồi load fallback scopes riêng. ✅ Logic đúng — Org scope load cả tenant + platform; Tenant scope chỉ load platform.

Query filter OrgId: `x.OrgId == orgId` dùng nhất quán ở `GetByGroupAsync`, `CreateAsync`, `UpdateAsync`, `SaveGroupAsync`, `DeleteAsync`. ✅

### 2. Backward compat

`TenantSettingScope`: `Level = Tenant`, `OrgId = null`, `IsAdmin = false`. ✅ Mặc định giống hành vi cũ.

Constructor `SettingManager`: `_scope = scope ?? new TenantSettingScope()`. ✅ Host không truyền scope → Tenant scope như trước.

`ResolveScopeContextAsync`: Tenant case trả `(tenantId, null)` — giống `RequireTenantIdAsync` cũ. ✅

Unique index `(TenantId, OrgId, Key)` — row cũ có `OrgId = NULL`, SQL Server coi NULL bằng nhau → `(TenantId, NULL, Key)` vẫn unique. ✅ Đúng ngữ nghĩa.

### 3. Security

| Điểm | Kết quả |
|---|---|
| `RealmSettingScope.IsAdmin`: kiểm claim `role` / `ClaimTypes.Role` cho "Admin", "TenantAdmin", "OrgAdmin" | ✅ |
| Platform realm → `IsAdmin = true` luôn | ✅ Hợp lý — đội vận hành là admin |
| `EnsureReadOnlyGuard`: kiểm `IsReadOnly` trên entity + definition, bypass khi `_scope.IsAdmin` | ✅ |
| `OrgSettingController`: **KHÔNG có `[Authorize]`** class-level hay action-level | ⚠️ xem góp ý #1 |
| `SettingController` (tenant): **KHÔNG có `[Authorize]`** | ⚠️ xem góp ý #2 |

### 4. DB

`SettingEntityConfiguration.cs:48`: `HasIndex(x => new { x.TenantId, x.OrgId, x.Key }).IsUnique()` — ✅
`SettingEntityConfiguration.cs:49`: `HasIndex(x => new { x.TenantId, x.OrgId, x.Group })` — ✅
`builder.Property(x => x.OrgId)` dòng 46: nullable mặc định. ✅

### 5. Cache

`CreateGroupCacheParam` (dòng 447–451): `.WithParam("orgId", orgId?.ToString() ?? "null")`. ✅ OrgId nằm trong cache key.

`InvalidateGroupCacheAsync` (dòng 478): xoá theo `(tenantId, orgId, group)`. ✅ Chỉ xoá đúng scope đang ghi.

**Lưu ý**: khi Tenant value đổi, cache Org scope **không bị invalidate** — Org scope lần đọc tiếp vẫn thấy giá trị cũ trong cache cho đến khi cache hết hạn. Xem góp ý #3.

### 6. Convention

- Namespace đúng: `Platform.Modules.Setting.Services`, `Platform.Modules.Setting.Authorization`, `Platform.Modules.Setting.API.Controllers`. ✅
- Error code `OrgRequired = "98109"` — đúng khối `981xx` của Setting. ✅
- Permission naming: `Org.Setting.View/Manage`, `Tenant.Setting.View/Manage` — nhất quán với `Platform.Setting.View/Manage`. ✅

### 7. Test coverage

25 test pass. Phủ:
- Scope 3 trạng thái: 5 test ✅
- Realm detection (4 case): ✅
- Admin role detection (5 case): ✅
- Fallback chain (6 case): ✅
- ReadOnly bypass (3 case): ✅
- Architecture test (1): ✅
- Auth integration (1): ✅

## Góp ý

| # | Mức | Vị trí | Tiêu chí | Góp ý | Đề xuất |
|---|---|---|---|---|---|
| 1 | nên sửa | `OrgSettingController.cs` class-level | Security / BR-016 | Controller **không có `[Authorize]`** — bất kỳ ai đăng nhập App đều gọi được API Org settings. Plan ghi cần `OrgSettingPermissions.View` hoặc `TenantSettingPermissions.View` (quyền bao trùm). | Thêm `[Authorize]` hoặc custom policy kết hợp `Org.Setting.View OR Tenant.Setting.View` cho read, `Org.Setting.Manage OR Tenant.Setting.Manage` cho write. Có thể dùng compound policy hoặc kiểm trong action. |
| 2 | ghi chú | `SettingController.cs` class-level | Security / BR-016 | Controller tenant cũng **không có `[Authorize]`** — đây là thiết kế cũ ("host nội bộ tự bảo vệ nếu cần"). Tuy nhiên với BR-016 mới (quyền theo phạm vi), nên cân nhắc thêm `[Authorize(TenantSettingPermissions.View)]` tương tự PlatformSettingController. | Nếu host luôn tự bọc quyền thì giữ nguyên; nếu muốn module tự bảo vệ → thêm `[Authorize]`. Quyết định thuộc SA. |
| 3 | ghi chú | `SettingManager.cs#InvalidateGroupCacheAsync` | Cache consistency | Khi Tenant value đổi, cache của Org scope (cùng group) không bị xoá. Org đọc lại form vẫn thấy giá trị kế thừa cũ cho đến khi cache hết hạn. Với TTL ngắn (vài phút) thì chấp nhận được; TTL dài thì Org thấy giá trị lỗi thời. | Ghi nhận — nếu TTL cache ≤ 5 phút thì chấp nhận được. Nếu cần real-time → khi invalidate Tenant/Platform scope, cần broadcast invalidate cho tất cả OrgId trong tenant. Phức tạp — làm sau nếu có yêu cầu. |
| 4 | ghi chú | `SettingFallbackTests.cs` + `SettingReadOnlyBypassTests.cs` | Test / DRY | Hai file test có helper trùng: `PassThroughCache`, `InlineProvider`, `FixedScope`. `SettingReadOnlyBypassTests` dùng `SettingFallbackTests.InMemorySettingStore` (internal). Hoạt động nhưng nếu helper dùng nhiều test file nên tách ra `TestHelpers/`. | Nên sửa khi thêm test mới — không gấp. |

## Kết luận

**0 góp ý "phải sửa"**. 1 "nên sửa" (#1 — `[Authorize]` cho `OrgSettingController`), 3 "ghi chú" (ghi nhận, không chặn).

Code đúng logic nghiệp vụ (3 phạm vi, fallback, admin bypass, permission model), backward compatible, test phủ đủ edge case chính.

## Bằng chứng (vòng 1)

- [x] Đọc 15 file thay đổi qua codegraph + Read
- [x] Kiểm 7 mục checklist
- [x] Bảng góp ý: 0 phải sửa, 1 nên sửa, 3 ghi chú

---

## Vòng sửa 1 — BE-1 + FE-1..3

| Vòng | Góp ý | Task # | Lá | Cách xử lý | Kết quả |
|---|---|---|---|---|---|
| 1 | BE-1: `OrgSettingController` thiếu `[Authorize]` | 03 | backend | Thêm `[Authorize(OrgSettingPermissions.View)]` class-level + `Manage` trên write | Sửa tại vòng 1, verify vòng 2 phát hiện cần composite |
| 1 | FE-1: Kit `handleSave` filter readOnly cả admin | 04 | frontend | Filter: `!(item.isReadOnly && !connectionIsAdmin)` | ✅ verify vòng 2 |
| 1 | FE-2: Sample `SettingControl` disabled hardcoded | 04 | frontend | `(item.isReadOnly && !isAdmin) \|\| readOnly` | ✅ verify vòng 2 |
| 1 | FE-3: `ShellSettingPage` thiếu `isAdmin` | 04 | frontend | `detectIsAdmin(shell)` đọc JWT role claims | ✅ verify vòng 2 |

## Vòng sửa 2 — NEW-1 + NEW-2

| Vòng | Góp ý | Task # | Lá | Cách xử lý | Kết quả |
|---|---|---|---|---|---|
| 2 | NEW-1: `OrgSettingController` chỉ `[Authorize]` → admin tenant bị 403 (BR-016) | 03 | backend | Đổi sang `[Authorize]` + `HasOrgSettingAccess()` kiểm composite: `Org.Setting.*` HOẶC `Tenant.Setting.*` | ✅ verify vòng 3 |
| 2 | NEW-2: `SettingController` (Tenant) thiếu `[Authorize]` class-level | 03 | backend | Thêm `[Authorize(Policy = TenantSettingPermissions.View)]` class-level + `Manage` trên write | ✅ verify vòng 3 |

## Vòng 3 — Verify

### Bảng verify

| # | Điểm | AC | Trạng thái | Ghi chú |
|---|---|---|---|---|
| 1 | FE-1: Kit `handleSave` admin bypass | SET-AC-026 | ✅ | Line 235: `!(item.isReadOnly && !connectionIsAdmin)` |
| 2 | FE-2: Sample `SettingControl` disabled | SET-AC-026 | ✅ | Line 359: `(item.isReadOnly && !isAdmin) \|\| readOnly`; line 422: `item.isReadOnly && !isAdmin` |
| 3 | FE-3: `ShellSettingPage` truyền `isAdmin` | SET-AC-026 | ✅ | `detectIsAdmin(shell)` → `configureShellSetting` truyền `isAdmin` |
| 4 | BE-1: `OrgSettingController` `[Authorize]` | SET-AC-009, SET-AC-028 | ✅ | Class-level `[Authorize]` (line 18) |
| 5 | NEW-1: Composite permission `HasOrgSettingAccess` | SET-AC-028, SET-AC-029, SET-BR-016 | ✅ | View: `Org.Setting.View \|\| Tenant.Setting.View \|\| Tenant.Setting.Manage`; Manage: `Org.Setting.Manage \|\| Tenant.Setting.Manage` |
| 6 | NEW-2: `SettingController` `[Authorize]` Tenant | SET-AC-030, SET-AC-031 | ✅ | Class-level `TenantSettingPermissions.View` (line 17); write ops: `Manage` (lines 54, 78, 90, 102) |

### Góp ý mới

| # | Mức | Vị trí | AC | Góp ý | Đề xuất |
|---|---|---|---|---|---|
| R3-1 | ghi chú | `Sample/clients/web/src/pages/SettingPage.tsx#handleSave:131` | SET-AC-026 | Sample standalone `SettingPage.handleSave` vẫn filter `!item.isReadOnly` cứng (có comment TODO). Chỉ ảnh hưởng Sample standalone page — không ảnh hưởng kit hay ShellSettingPage (dùng kit). | Sửa khi Sample standalone page cần admin bypass; không gấp vì ShellSettingPage là entry chính. |

### Kết luận vòng 3

**0 phải sửa, 0 nên sửa mới, 1 ghi chú.** 6/6 điểm verify ✅. Review vòng 3 đạt.
