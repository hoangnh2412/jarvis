# 03 — Migration Seed: InsertData cho system roles + policies (DEC-ARC-007 step 03)

## Mục tiêu

Chuyển seed data cố định (3 system roles, 8 policies, rules, ADMIN wildcard claim) từ runtime seed sang SQL migration idempotent, theo DEC-ARC-007.

## Thay đổi

### Files tạo mới

| File | Mô tả |
|------|--------|
| `frameworks/Platform.Authorization.EntityFramework/Persistence/AuthorizationSeedConstants.cs` | GUID cố định cho 3 roles, 8 policies, 8 rules — dùng chung giữa migration SQL và runtime seed fallback |
| `frameworks/Platform.Authorization.EntityFramework/Persistence/AuthorizationSeedMigration.cs` | Extension method `ApplySeedMigrationAsync()` — sinh SQL INSERT ... ON CONFLICT DO NOTHING cho PostgreSQL, idempotent |

### Files sửa

| File | Thay đổi |
|------|----------|
| `frameworks/Platform.Authorization.EntityFramework/Persistence/AuthorizationSeeder.cs` | `AddPlatformDefaults()` dùng GUID cố định từ `AuthorizationSeedConstants` thay vì `Guid.NewGuid()`. Signature `NewSystemRole`/`NewSystemPolicy` nhận `Guid id`/`Guid policyId` |
| `modules/identity/Platform.Modules.IdentityAdmin/Authorization/SystemAuthorizationAligner.cs` | `AlignAsync()` bỏ phần seed permission/policy cho TenantAdmin/OrgAdmin (đã chuyển sang engine ở step 02). Giữ: catalog seed fallback, `EnsureBootstrapAdminAsync`, `EnsurePlatformTenantClaimsForAdminUsersAsync` |
| `Sample/Extensions/SampleMigrateExtensions.cs` | `SeedSampleMasterAuthorizationAsync()` gọi `ApplySeedMigrationAsync()` trước runtime seed. `EnsureAdminPermissionWildcardAsync()` đã nằm trong migration SQL |

### Seed data trong migration

**3 System Roles** (identity.AspNetRoles):

| Id | Name | RoleLevel | IsSystemRole |
|----|------|-----------|--------------|
| 10000000-...-000000000001 | ADMIN | 1000 | true |
| 10000000-...-000000000002 | TENANT_ADMIN | 900 | true |
| 10000000-...-000000000003 | ORG_ADMIN | 800 | true |

**8 Policies** (identity.policies):

| Id | Code | Name |
|----|------|------|
| 20000000-...-000000000001 | SAME_TENANT | Cùng tenant |
| 20000000-...-000000000002 | SAME_ORG | Cùng đơn vị |
| 20000000-...-000000000004 | OWNER_ONLY | Chỉ của mình |
| 20000000-...-000000000006 | APPROVE_LIMIT | Hạn mức duyệt |
| 20000000-...-000000000007 | SAME_ORGANIZATIONAL_UNIT | Cùng đơn vị tổ chức |
| 20000000-...-000000000008 | SAME_LEGAL_ENTITY | Cùng pháp nhân |
| 20000000-...-000000000009 | WITHIN_OU_SUBTREE | Trong nhánh đơn vị |
| 20000000-...-00000000000a | SAME_POSITION | Cùng vị trí |

**1 RoleClaim** (identity.AspNetRoleClaims):
- ADMIN role → Permission = "*" (wildcard)

### Ghi chú

- **8 policies** thay vì 7 theo task description — thêm SAME_POSITION đã có trong `OrgAuthorizationSeed.Configure()`. Đây là policy platform, không phải product-specific.
- OrgAuthorizationSeed.Configure() **giữ nguyên** — đã dùng GUID cố định từ trước, trùng với `AuthorizationSeedConstants`.
- Runtime seed (`AuthorizationSeeder.SeedAsync`) vẫn hoạt động như fallback — kiểm tra "đã có thì bỏ qua". Sau migration, nó là no-op cho platform data.
- Tests (`TestSeeds.Business()`) **không bị ảnh hưởng** — test dùng `BuildCatalog(Business)` trực tiếp, không qua DI.

## Bằng chứng

### Build

```
dotnet build --nologo -v q
    6 Warning(s)
    0 Error(s)
```

### Test — Authorization (178 tests)

```
dotnet test --filter "FullyQualifiedName~Authorization"
Passed!  - Failed: 0, Passed: 178, Skipped: 0, Total: 178
```

### Test — IdentityAdmin (44 tests)

```
dotnet test --filter "FullyQualifiedName~IdentityAdmin"
Passed!  - Failed: 0, Passed: 44, Skipped: 0, Total: 44
```
