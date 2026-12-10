# 01-plan-backend — Breakdown kỹ thuật backend .NET cho module Setting 3 phạm vi

> **WF-002** · step `01-plan-backend` · owner `backend-developer`
> Skill: `minipower-backend-plan-dotnet`

## Tổng quan gap

Code hiện tại hỗ trợ **2 phạm vi** (Platform / Tenant) qua `ISettingScope.IsPlatform` (bool).
Tài liệu yêu cầu **3 phạm vi** (Platform / Tenant / Org) + fallback chain + quyền bao trùm.

### Điểm cần thay đổi theo BR

| BR | Gap | Ảnh hưởng |
|---|---|---|
| `SET-BR-001` | `ISettingScope.IsPlatform` bool → cần 3 trạng thái | Entity, Scope, Manager, Controller |
| `SET-BR-014` | Entity chỉ có `TenantId`, unique index `TenantId + Key` → thiếu `OrgId` | Entity, DB config, Migration |
| `SET-BR-015` | `GetAsync` query 1 phạm vi → cần fallback chain Org → Tenant → Platform → default | Manager.GetAsync, GetFormAsync |
| `SET-BR-007` | `IsReadOnly` reject tuyệt đối → admin được bypass | Manager.UpdateAsync, SaveGroupAsync, DeleteAsync |
| `SET-BR-016` | Chỉ có `PlatformSettingPermissions` → cần Tenant + Org permissions | Permissions, Controller, DI |

---

## 1. Entity & DB Migration

### 1.1 Thêm property `OrgId` vào `ISettingEntity`

| Mục | Chi tiết |
|---|---|
| **File** | `frameworks/Platform.DDD.Domain/Entities/ISettingEntity.cs` |
| **Thay đổi** | Thêm property `Guid? OrgId { get; set; }` — nullable vì Platform và Tenant scope không có Org |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-016, SET-AC-017, SET-AC-018 |
| **Phức tạp** | **S** |

### 1.2 Cập nhật entity `Setting`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.EntityFramework/Entities/Setting.cs` |
| **Thay đổi** | Thêm property `Guid? OrgId { get; set; }` implement `ISettingEntity.OrgId` |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **S** |

### 1.3 Đổi EF configuration — unique index và cột mới

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.EntityFramework/EntityConfigurations/SettingEntityConfiguration.cs` |
| **Thay đổi** | (a) Thêm `builder.Property(x => x.OrgId)` — nullable. (b) Đổi unique index từ `{ TenantId, Key }` thành `{ TenantId, OrgId, Key }`. (c) Đổi index từ `{ TenantId, Group }` thành `{ TenantId, OrgId, Group }`. |
| **FR** | SET-FR-003, SET-FR-005 |
| **AC** | SET-AC-006, SET-AC-019 |
| **Phức tạp** | **S** |

### 1.4 EF Migration — thêm cột `OrgId`, đổi index

| Mục | Chi tiết |
|---|---|
| **Thay đổi** | Tạo migration mới: (a) `AddColumn OrgId Guid? nullable` trên bảng `Setting`. (b) `DropIndex IX_Setting_TenantId_Key`. (c) `CreateIndex IX_Setting_TenantId_OrgId_Key` (unique). (d) `DropIndex IX_Setting_TenantId_Group`. (e) `CreateIndex IX_Setting_TenantId_OrgId_Group`. Dữ liệu cũ: `OrgId = null` cho tất cả row hiện tại (Platform + Tenant scope). |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-006, SET-AC-016 |
| **Phức tạp** | **M** |

**Chi tiết migration DB:**

| Thao tác | Bảng | Cột/Index | Ghi chú |
|---|---|---|---|
| `ADD COLUMN` | `Setting` | `OrgId GUID NULL` | Row cũ giữ NULL (= Platform hoặc Tenant scope) |
| `DROP INDEX` | `Setting` | `IX_Setting_TenantId_Key` (unique) | Thay bằng index 3 cột |
| `CREATE UNIQUE INDEX` | `Setting` | `IX_Setting_TenantId_OrgId_Key` on `(TenantId, OrgId, Key)` | NULL OrgId vẫn unique nhờ SQL Server xử lý NULL trong unique index — cần `WHERE OrgId IS NOT NULL` + index riêng `WHERE OrgId IS NULL` nếu gặp vấn đề; hoặc dùng `HasFilter` |
| `DROP INDEX` | `Setting` | `IX_Setting_TenantId_Group` | Thay bằng index 3 cột |
| `CREATE INDEX` | `Setting` | `IX_Setting_TenantId_OrgId_Group` on `(TenantId, OrgId, Group)` | Phục vụ query theo nhóm |

> **Lưu ý:** SQL Server unique index coi 2 NULL bằng nhau → chỉ 1 row `(TenantId=X, OrgId=NULL, Key=Y)` được tồn tại. Hành vi này đúng mong muốn: Tenant scope (OrgId=NULL) chỉ có 1 row mỗi Key per Tenant.

---

## 2. Scope — từ bool sang enum 3 trạng thái

### 2.1 Đổi `ISettingScope` sang enum

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/ISettingScope.cs` |
| **Thay đổi** | Thay `bool IsPlatform` bằng `SettingScopeLevel Level { get; }` với enum `SettingScopeLevel { Platform, Tenant, Org }`. Hoặc giữ interface cũ và thêm property mới — phương án ưu tiên: **thay thẳng** vì chỉ 3 implementation đều trong module Setting. |
| **FR** | SET-FR-003, SET-FR-004 |
| **AC** | SET-AC-016, SET-AC-017, SET-AC-018 |
| **Phức tạp** | **S** |

### 2.2 Tạo enum `SettingScopeLevel`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingScopeLevel.cs` (mới) |
| **Thay đổi** | `public enum SettingScopeLevel { Platform, Tenant, Org }` |
| **FR** | SET-FR-003, SET-FR-004 |
| **AC** | SET-AC-016, SET-AC-017 |
| **Phức tạp** | **S** |

### 2.3 Cập nhật `TenantSettingScope`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/TenantSettingScope.cs` |
| **Thay đổi** | `Level => SettingScopeLevel.Tenant` (thay `IsPlatform => false`) |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-018 |
| **Phức tạp** | **S** |

### 2.4 Cập nhật `RealmSettingScope` — phân biệt 3 scope từ JWT

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.API/Services/RealmSettingScope.cs` |
| **Thay đổi** | Đọc realm (Platform/App) + kiểm tra header `X-Org-Id` hoặc `ICurrentOrg.GetIdAsync()` để xác định Level: Platform realm → `Platform`; App realm + có OrgId → `Org`; App realm + không có OrgId → `Tenant`. |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-016, SET-AC-017 |
| **Phức tạp** | **M** |

### 2.5 Thêm `OrgSettingScope` cho reserved Org ID (tương tự PlatformSettingScope)

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/PlatformSettingScope.cs` — mở rộng hoặc tạo file riêng |
| **Thay đổi** | Không cần reserved OrgId — Org scope dùng `OrgId` thực từ `ICurrentOrg`. Nhưng cần update `PlatformSettingScope` nếu cần. Giữ nguyên `PlatformSettingScope.TenantId` cho Platform scope. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **S** |

---

## 3. Manager — logic nghiệp vụ

### 3.1 Inject `ICurrentOrg` vào `SettingManager`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` (constructor) |
| **Thay đổi** | Thêm tham số `ICurrentOrg<TOrg>` (hoặc `Func<Task<Guid?>>` orgIdResolver) vào constructor. Generic type thêm `TOrg` constraint `where TOrg : class, ICurrentOrgIdentity`. |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **M** |

### 3.2 Thay `RequireTenantIdAsync` → `ResolveScopeContextAsync`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` |
| **Thay đổi** | Method mới trả `(Guid tenantId, Guid? orgId)` dựa vào `ISettingScope.Level`: **(1)** `Platform` → reserved TenantId + SwitchDbContext, orgId=null; **(2)** `Tenant` → `ICurrentTenant.GetIdAsync()`, orgId=null; **(3)** `Org` → `ICurrentTenant.GetIdAsync()` + `ICurrentOrg.GetIdAsync()`, validate orgId not null. |
| **FR** | SET-FR-003, SET-FR-004, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-016, SET-AC-017, SET-AC-018 |
| **Phức tạp** | **M** |

### 3.3 `GetAsync` — fallback chain Org → Tenant → Platform → default

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `GetAsync` |
| **Thay đổi** | (a) Resolve scope → `(tenantId, orgId)`. (b) Nếu `Org`: query `TenantId + OrgId + Key`; không có → query `TenantId + OrgId=null + Key` (Tenant); không có → query `PlatformSettingScope.TenantId + OrgId=null + Key` (Platform); không có → return null. (c) Nếu `Tenant`: query `TenantId + OrgId=null + Key`; không có → query Platform; không có → return null. (d) Nếu `Platform`: query `PlatformSettingScope.TenantId + OrgId=null + Key`; không có → return null. Cache key phải bao gồm `orgId`. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-015, SET-AC-016, SET-AC-017, SET-AC-018, SET-AC-027 |
| **Phức tạp** | **L** |

### 3.4 `GetFormAsync` — hiển thị giá trị kế thừa

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `GetFormAsync` |
| **Thay đổi** | (a) Merge giá trị từ chuỗi kế thừa vào `SettingFormItemModel`: nếu phạm vi hiện tại chưa persist → tìm phạm vi trên (Org→Tenant→Platform→default). (b) Thêm thuộc tính `InheritedFrom` (string? — "Tenant"/"Platform"/null) vào `SettingFormItemModel` để UI biết giá trị đang hiển thị kế thừa từ đâu. (c) `IsPersisted` = true chỉ khi phạm vi **hiện tại** có row. |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-003, SET-AC-004 |
| **Phức tạp** | **L** |

### 3.5 `GetByGroupAsync` — filter theo OrgId

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `GetByGroupAsync` |
| **Thay đổi** | Query thêm filter `x.OrgId == orgId` (null cho Platform/Tenant scope). |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-002 |
| **Phức tạp** | **S** |

### 3.6 `CreateAsync` — gán OrgId

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `CreateAsync` |
| **Thay đổi** | (a) `entity.OrgId = orgId` (null cho Platform/Tenant). (b) Duplicate check: `x.Key == canonicalKey && x.OrgId == orgId`. |
| **FR** | SET-FR-003 |
| **AC** | SET-AC-007 |
| **Phức tạp** | **S** |

### 3.7 `SaveGroupAsync` — gán OrgId + IsReadOnly bypass cho admin

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `SaveGroupAsync` |
| **Thay đổi** | (a) Query existing: thêm `x.OrgId == orgId`. (b) Insert: gán `entity.OrgId = orgId`. (c) IsReadOnly check: thêm parameter `isAdmin` (bool) — nếu `isAdmin` thì bypass `IsReadOnly` check. Admin = caller có role Admin/TenantAdmin/OrgAdmin (resolve từ claims hoặc injected flag). |
| **FR** | SET-FR-003 |
| **AC** | SET-AC-006, SET-AC-009, SET-AC-026 |
| **Phức tạp** | **M** |

### 3.8 `UpdateAsync` — OrgId filter + IsReadOnly bypass

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `UpdateAsync` |
| **Thay đổi** | (a) Query: `x.Key == canonicalKey && x.OrgId == orgId`. (b) IsReadOnly check: bypass khi `isAdmin`. |
| **FR** | SET-FR-005 |
| **AC** | SET-AC-019, SET-AC-020 |
| **Phức tạp** | **S** |

### 3.9 `DeleteAsync` — OrgId filter + IsReadOnly bypass

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `DeleteAsync` |
| **Thay đổi** | (a) Query: `x.Key == canonicalKey && x.OrgId == orgId`. (b) IsReadOnly check: bypass khi `isAdmin`. |
| **FR** | SET-FR-006 |
| **AC** | SET-AC-021, SET-AC-022 |
| **Phức tạp** | **S** |

### 3.10 Cache key — bao gồm OrgId

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` : `CreateGroupCacheParam`, `GetPersistedGroupAsync`, `InvalidateGroupCacheAsync` |
| **Thay đổi** | (a) `CacheParam` thêm `.WithParam("orgId", orgId?.ToString() ?? "null")`. (b) `GetPersistedGroupAsync` query thêm `x.OrgId == orgId`. (c) Invalidate cache khi fallback → phải invalidate cả OrgId cache khi Tenant/Platform value thay đổi (broadcast). |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **M** |

### 3.11 `SettingModel` — thêm `OrgId`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Models/SettingModel.cs` |
| **Thay đổi** | Thêm property `Guid? OrgId { get; init; }`. Cập nhật `ToPersistedModel` và `ToPlaintextModel` mapping `OrgId`. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **S** |

### 3.12 `SettingFormItemModel` — thêm `InheritedFrom`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Models/SettingFormItemModel.cs` |
| **Thay đổi** | Thêm `string? InheritedFrom { get; init; }` ("Platform" / "Tenant" / null). UI dùng để hiển thị badge "kế thừa từ…". |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-004 |
| **Phức tạp** | **S** |

---

## 4. Permissions — 3 bộ quyền

### 4.1 Tạo `TenantSettingPermissions`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Authorization/TenantSettingPermissions.cs` (mới) |
| **Thay đổi** | `View = "Tenant.Setting.View"`, `Manage = "Tenant.Setting.Manage"` — implement `IPermissionDefinition`. Pattern giống `PlatformSettingPermissions`. |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-020, SET-AC-022 |
| **Phức tạp** | **S** |

### 4.2 Tạo `OrgSettingPermissions`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Authorization/OrgSettingPermissions.cs` (mới) |
| **Thay đổi** | `View = "Org.Setting.View"`, `Manage = "Org.Setting.Manage"` — implement `IPermissionDefinition`. |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-020, SET-AC-022 |
| **Phức tạp** | **S** |

### 4.3 Quyền bao trùm: tenant → Org (BR-016)

| Mục | Chi tiết |
|---|---|
| **File** | Controller / authorization handler |
| **Thay đổi** | Admin tenant có `Tenant.Setting.Manage` được sửa cài đặt Org trong tenant đó. Hiện thực bằng custom `IAuthorizationHandler` hoặc kiểm trong controller: nếu scope = Org, kiểm cả `Org.Setting.Manage` **hoặc** `Tenant.Setting.Manage` (fallback quyền). |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-026 |
| **Phức tạp** | **M** |

---

## 5. Controller — thêm Authorize + OrgId route

### 5.1 Cập nhật `SettingController` — thêm `[Authorize]` Tenant scope

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.API/Controllers/SettingController.cs` |
| **Thay đổi** | (a) Thêm `[Authorize(Policy = TenantSettingPermissions.View)]` ở class-level. (b) Thêm `[Authorize(Policy = TenantSettingPermissions.Manage)]` trên write operations (`SaveGroupAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`). Hiện tại controller này KHÔNG có `[Authorize]`. |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-020, SET-AC-022 |
| **Phức tạp** | **S** |

### 5.2 Tạo `OrgSettingController` — route `/api/v1/org/settings`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.API/Controllers/OrgSettingController.cs` (mới) |
| **Thay đổi** | (a) Route: `/api/v{version:apiVersion}/org/settings`. (b) Authorize class: `OrgSettingPermissions.View` **hoặc** `TenantSettingPermissions.View` (quyền bao trùm). (c) Write operations: `OrgSettingPermissions.Manage` **hoặc** `TenantSettingPermissions.Manage`. (d) Cùng action set như `PlatformSettingController` / `SettingController`, delegate sang `ISettingManager`. (e) Extends `AppApiControllerBase` (Org nằm trong realm App). |
| **FR** | SET-FR-001, SET-FR-002, SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-001, SET-AC-002, SET-AC-003, SET-AC-004, SET-AC-006, SET-AC-009, SET-AC-026 |
| **Phức tạp** | **M** |

### 5.3 Cập nhật `PlatformSettingController` — không đổi logic, chỉ verify

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.API/Controllers/PlatformSettingController.cs` |
| **Thay đổi** | Không đổi route hay authorize (đã có `PlatformSettingPermissions`). Verify rằng `RealmSettingScope` trả `Level = Platform` cho phiên Platform. |
| **FR** | SET-FR-001, SET-FR-002, SET-FR-003 |
| **AC** | SET-AC-017 |
| **Phức tạp** | **S** |

---

## 6. DI / Registration

### 6.1 Đăng ký `ICurrentOrg` cho SettingManager

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting.API/Extensions/` hoặc host DI setup |
| **Thay đổi** | Cập nhật `AddCoreSetting<TSetting, TUnitOfWork, TTenant>()` → `AddCoreSetting<TSetting, TUnitOfWork, TTenant, TOrg>()` thêm generic `TOrg`. Đăng ký `RealmSettingScope` → `ISettingScope` (đã có). Đảm bảo `ICurrentOrg<TOrg>` đã registered từ module Org. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **M** |

---

## 7. Error Codes

### 7.1 Thêm error code `OrgRequired`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/SettingErrorCode.cs` |
| **Thay đổi** | Thêm `public const string OrgRequired = "98109"` — khi scope = Org nhưng thiếu OrgId. |
| **FR** | SET-FR-003, SET-FR-004 |
| **AC** | SET-AC-016 |
| **Phức tạp** | **S** |

---

## 8. Interface `ISettingManager`

### 8.1 Cập nhật signature (nếu cần)

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/Platform.Modules.Setting/Services/ISettingManager.cs` |
| **Thay đổi** | (a) Nếu `isAdmin` bypass ReadOnly được truyền qua tham số: thêm `bool isAdmin = false` vào `SaveGroupAsync`, `UpdateAsync`, `DeleteAsync`. (b) Hoặc dùng injected service (ưu tiên hơn — không phá signature). Quyết định ở bước develop. |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-026 |
| **Phức tạp** | **S** |

---

## 9. Unit Test

### 9.1 Mở rộng `SettingScopeTests` — 3 trạng thái

| Mục | Chi tiết |
|---|---|
| **File** | `UnitTest/Setting/SettingScopeTests.cs` |
| **Thay đổi** | (a) Thêm test `Org_scope_uses_current_org` — scope Org, verify orgId được gán. (b) Cập nhật `FixedScope` → dùng `SettingScopeLevel`. (c) Cập nhật `CreateManager` → inject mock `ICurrentOrg`. (d) Test `RealmSettingScope` với 3 case: Platform/Tenant/Org. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-016, SET-AC-017, SET-AC-018 |
| **Phức tạp** | **M** |

### 9.2 Test fallback chain

| Mục | Chi tiết |
|---|---|
| **File** | `UnitTest/Setting/SettingFallbackTests.cs` (mới) |
| **Thay đổi** | (a) Test Org chưa có → kế thừa Tenant. (b) Test Org + Tenant chưa có → kế thừa Platform. (c) Test không có ở mọi phạm vi → trả null/default. (d) Test Org có giá trị riêng → không fallback. |
| **FR** | SET-FR-004 |
| **AC** | SET-AC-015, SET-AC-016, SET-AC-027 |
| **Phức tạp** | **M** |

### 9.3 Test IsReadOnly bypass cho admin

| Mục | Chi tiết |
|---|---|
| **File** | `UnitTest/Setting/SettingReadOnlyBypassTests.cs` (mới) |
| **Thay đổi** | (a) Test người dùng thường → reject khi sửa ReadOnly. (b) Test admin → bypass thành công. |
| **FR** | SET-FR-003, SET-FR-005, SET-FR-006 |
| **AC** | SET-AC-009, SET-AC-020, SET-AC-022, SET-AC-026 |
| **Phức tạp** | **S** |

---

## SET-FR-007 — Khai báo danh mục

| Mục | Chi tiết |
|---|---|
| **Thay đổi** | **Không đổi.** Definition (nhóm + mã + kiểu + mặc định) không phụ thuộc scope. `SettingDefinitionRegistry` giữ nguyên. |
| **FR** | SET-FR-007 |
| **AC** | (không có AC mới) |
| **Phức tạp** | — |

---

## Tổng hợp theo FR

| FR | Mô tả | Dòng breakdown | Phức tạp tổng |
|---|---|---|---|
| **SET-FR-001** | Xem danh sách nhóm | 5.2 (OrgSettingController), 5.3 (verify) | S |
| **SET-FR-002** | Xem form theo nhóm | 3.4 (GetFormAsync fallback), 3.12 (InheritedFrom), 5.2 | L |
| **SET-FR-003** | Lưu cài đặt theo nhóm | 1.1–1.4, 2.1–2.4, 3.1–3.2, 3.6–3.7, 4.1–4.3, 5.1–5.2, 7.1 | L |
| **SET-FR-004** | Đọc giá trị cài đặt | 3.3 (fallback chain), 3.10 (cache), 3.11 (OrgId model) | L |
| **SET-FR-005** | Cập nhật một mục | 3.8 (UpdateAsync), 4.1–4.3, 5.1–5.2 | M |
| **SET-FR-006** | Xoá giá trị một mục | 3.9 (DeleteAsync), 4.1–4.3, 5.1–5.2 | M |
| **SET-FR-007** | Khai báo danh mục | Không đổi | — |

## Tổng hợp migration DB

| Thao tác | Đối tượng | Mô tả |
|---|---|---|
| `ADD COLUMN` | `Setting.OrgId` | `Guid?` nullable — row cũ giữ NULL |
| `DROP + CREATE UNIQUE INDEX` | `IX_Setting_TenantId_OrgId_Key` | Thay thế `IX_Setting_TenantId_Key` |
| `DROP + CREATE INDEX` | `IX_Setting_TenantId_OrgId_Group` | Thay thế `IX_Setting_TenantId_Group` |

**Không cần data migration** — row hiện tại (Platform scope: TenantId=reserved, OrgId=NULL; Tenant scope: TenantId=real, OrgId=NULL) giữ đúng ngữ nghĩa.

## Bằng chứng

- [x] Danh sách component/entity/handler/API cần thêm hoặc sửa: 22 dòng, >= 1 dòng mỗi FR (SET-FR-001 đến SET-FR-007)
- [x] Mỗi dòng gắn trace SET-FR-* và SET-AC-*
- [x] Gắn độ phức tạp S/M/L cho mỗi dòng
- [x] Liệt kê migration DB cần thiết: 1 cột mới (OrgId), 2 index thay thế
