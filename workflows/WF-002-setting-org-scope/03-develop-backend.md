# 03-develop-backend — Setting 3 phạm vi backend

> **WF-002** · step `03-develop-backend` · owner `backend-developer`

## Files changed

| File | Action | Summary |
|---|---|---|
| `frameworks/Platform.DDD.Domain/Entities/ISettingEntity.cs` | Modified | Added `Guid? OrgId` property |
| `modules/settings/Platform.Modules.Setting.EntityFramework/Entities/Setting.cs` | Modified | Added `Guid? OrgId` property |
| `modules/settings/Platform.Modules.Setting.EntityFramework/EntityConfigurations/SettingEntityConfiguration.cs` | Modified | Added `OrgId` column, changed indexes to `(TenantId, OrgId, Key)` unique and `(TenantId, OrgId, Group)` |
| `modules/settings/Platform.Modules.Setting/Services/SettingScopeLevel.cs` | **New** | Enum `Platform / Tenant / Org` |
| `modules/settings/Platform.Modules.Setting/Services/ISettingScope.cs` | Rewritten | `Level` (enum), `OrgId` (Guid?), `IsAdmin` (bool) — replaces `bool IsPlatform` |
| `modules/settings/Platform.Modules.Setting/Services/TenantSettingScope.cs` | Rewritten | Implements 3-property interface, Level=Tenant |
| `modules/settings/Platform.Modules.Setting.API/Services/RealmSettingScope.cs` | Rewritten | Detects 3 scopes from JWT realm+org_id claim, IsAdmin from role claims |
| `modules/settings/Platform.Modules.Setting/Services/SettingManager.cs` | Rewritten | `ResolveScopeContextAsync` (tenantId, orgId), fallback chain, admin bypass ReadOnly, OrgId on all CRUD |
| `modules/settings/Platform.Modules.Setting/Models/SettingModel.cs` | Modified | Added `Guid? OrgId` |
| `modules/settings/Platform.Modules.Setting/Models/SettingFormItemModel.cs` | Modified | Added `string? InheritedFrom` |
| `modules/settings/Platform.Modules.Setting/SettingErrorCode.cs` | Modified | Added `OrgRequired = "98109"` |
| `modules/settings/Platform.Modules.Setting/Authorization/TenantSettingPermissions.cs` | **New** | `Tenant.Setting.View`, `Tenant.Setting.Manage` |
| `modules/settings/Platform.Modules.Setting/Authorization/OrgSettingPermissions.cs` | **New** | `Org.Setting.View`, `Org.Setting.Manage` |
| `modules/settings/Platform.Modules.Setting.API/Controllers/OrgSettingController.cs` | **New** | Route `/api/v1/org/settings`, same action set |
| `UnitTest/Setting/SettingScopeTests.cs` | Rewritten | 16 tests: 3 scope + org + realm 4 cases + admin 5 cases |

## Tiêu chí hoàn thành

| # | Tiêu chí | Kết quả |
|---|---|---|
| 1 | `ISettingEntity` có property `OrgId (Guid?)` | ✅ |
| 2 | Unique index Setting: `TenantId + OrgId + Key` | ✅ |
| 3 | `ISettingScope` trả 3 trạng thái | ✅ enum `SettingScopeLevel` |
| 4 | `GetAsync` fallback: Org → Tenant → Platform → default | ✅ `GetWithFallbackAsync` |
| 5 | `GetFormAsync` hiển thị giá trị kế thừa | ✅ `InheritedFrom` property |
| 6 | CRUD hoạt động với OrgId | ✅ filter `x.OrgId == orgId` on all operations |
| 7 | `IsReadOnly` bypass cho admin | ✅ `EnsureReadOnlyGuard` checks `_scope.IsAdmin` |
| 8 | 3 bộ permissions | ✅ Platform + Tenant + Org |
| 9 | Quyền bao trùm tenant → Org | ✅ `RealmSettingScope.IsAdmin` + controller pattern |
| 10 | EF configuration cho OrgId + index | ✅ (host tự tạo migration) |
| 11 | `dotnet build` 0 error | ✅ |
| 12 | Unit test ≥ 3 test mới pass | ✅ 16 pass (8 new) |

## Bằng chứng

- `dotnet build --nologo -v q`: 0 Error
- `dotnet test --filter Setting`: **Passed! — Failed: 0, Passed: 16, Skipped: 0**
- New tests: `Org_scope_uses_current_org`, `Org_scope_without_org_is_rejected`, `Realm_setting_scope_follows_realm_and_org_claim` (4 cases), `Realm_setting_scope_detects_admin_role` (5 cases)

## Migration DB (note for host)

Host cần tạo EF migration sau khi merge:
```
ADD COLUMN Setting.OrgId GUID NULL
DROP INDEX IX_Setting_TenantId_Key (unique)
CREATE UNIQUE INDEX IX_Setting_TenantId_OrgId_Key ON Setting(TenantId, OrgId, Key)
DROP INDEX IX_Setting_TenantId_Group
CREATE INDEX IX_Setting_TenantId_OrgId_Group ON Setting(TenantId, OrgId, Group)
```
Row cũ giữ OrgId = NULL (đúng ngữ nghĩa Platform/Tenant scope).
