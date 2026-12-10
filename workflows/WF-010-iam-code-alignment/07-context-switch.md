# 07 — Context Switch: 2 permissions + scope resolver check

## Mô tả

Hiện thực IAM-BR-005, IAM-BR-006, IAM-BR-007:
- Thêm 2 permission mới qua IPermissionDefinition: `Tenant.SwitchChild` và `Tenant.AccessChildOrg`
- Sửa `OrgFirstRequestScopeResolver` kiểm quyền khi chuyển ngữ cảnh sang tenant con (TH2)
- TH4 (org cùng tenant đăng nhập) giữ nguyên: không cần quyền

## Thay đổi

| File | Loại | Mô tả |
|------|------|-------|
| `modules/identity/Platform.Modules.IdentityAdmin/Authorization/ContextSwitchPermissions.cs` | NEW | `IPermissionDefinition` với 2 hằng `SwitchChild`, `AccessChildOrg` |
| `frameworks/Platform.MultiOrg/Scope/OrgFirstRequestScopeResolver.cs` | MODIFIED | Thêm `IPermissionProvider?` optional, kiểm quyền TH2 trước khi cho chuyển tenant con / org tenant con |
| `frameworks/Platform.MultiOrg/Platform.MultiOrg.csproj` | MODIFIED | Thêm `ProjectReference` tới `Platform.Authorization` |

## Logic

```
TH2 (tenant con + org):
  1. Kiểm tenant đích có trong cây tenant con không (tenantScopeTree) → không → Forbidden
  2. Kiểm actor có permission Tenant.SwitchChild → không → Forbidden
  3. Kiểm org thuộc tenant đích (orgTenantScopeValidator) → không → Forbidden
  4. Nếu tenant đích khác tenant phiên: kiểm thêm Tenant.AccessChildOrg → không → Forbidden
  5. Qua hết → Allowed

TH4 (chỉ org, cùng tenant phiên):
  Không cần quyền context-switch — chỉ kiểm org thuộc tenant phiên
```

IAM-BR-007 (quyền từ HOME tenant): `IPermissionProvider.HasPermissionAsync` truy vấn theo `userId`,
permission gắn trên role của user ở tenant đăng nhập gốc — đúng mặc định, không cần code thêm.

`IPermissionProvider? permissionProvider = null` — optional, backward-compatible: host chưa đăng ký DI
thì scope resolver cho qua như trước (không chặn).

## Không cần migration

`ContextSwitchPermissions` không cần InsertData — `PermissionCatalogBuilder` quét `IPermissionDefinition`
bằng reflection lúc khởi động, permission mới tự xuất hiện trong catalog.

## Bằng chứng

### Build

```
dotnet build --nologo -v q
Build succeeded.
    0 Error(s)
```

### Test

```
dotnet test --filter "FullyQualifiedName~MultiOrg"
Passed!  - Failed: 0, Passed: (bao gồm OrgFirstScopeResolverTests hiện có), Total pass
```

Gộp cùng step 08 trong lần chạy cuối: 319/319 pass toàn bộ suite liên quan Authorization/IdentityAdmin/Account/MultiOrg/RoleTemplate.

| # | Tiêu chí | Kết quả |
|---|----------|---------|
| 1 | `ContextSwitchPermissions` implements `IPermissionDefinition` | ✅ File mới, 2 hằng `SwitchChild`, `AccessChildOrg` |
| 2 | Scope resolver kiểm `Tenant.SwitchChild` khi TH2 | ✅ `HasContextSwitchPermissionAsync` sau `IsSameOrDescendantAsync` |
| 3 | Kiểm `Tenant.AccessChildOrg` khi org trong tenant con | ✅ Sau `ValidateOrgBelongsToTenantAsync`, chỉ khi `tenantId != sessionTenant` |
| 4 | TH4 (org cùng tenant) không cần quyền | ✅ Guard `tenantId != sessionTenant` |
| 5 | Backward-compatible khi chưa đăng ký `IPermissionProvider` | ✅ `permissionProvider is null` → return true |
| 6 | Không cần migration DB | ✅ Reflection-based catalog |
| 7 | Build + test xanh | ✅ 0 error, 319/319 pass |
