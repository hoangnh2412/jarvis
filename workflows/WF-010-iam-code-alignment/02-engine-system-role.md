# 02 — Engine System Role Handling

## Quyết định

DEC-ARC-007: System roles (Admin, TenantAdmin, OrgAdmin) có hành vi phân quyền đặc biệt:

| Role | RBAC | ABAC |
|------|------|------|
| Admin (level >= 1000) | Auto pass ALL | Bypass hoàn toàn |
| TenantAdmin (level >= 900) | Auto pass ALL | SameTenant cố định |
| OrgAdmin (level >= 800) | Auto pass ALL | SameOrg cố định |
| Business (IsSystemRole=false) | Kiểm tra Permission claims | Kiểm tra Policy claims |

Priority khi user giữ nhiều system role: Admin > TenantAdmin > OrgAdmin (lấy max RoleLevel).

## File thay đổi

### Mới tạo

1. `frameworks/Platform.Authorization/Abstractions/ISystemRoleProvider.cs`
   - Enum `SystemRoleKind` (None=0, OrgAdmin=800, TenantAdmin=900, Admin=1000)
   - Interface `ISystemRoleProvider.GetSystemRoleAsync(userId)` → `SystemRoleKind`

2. `frameworks/Platform.Authorization.EntityFramework/Services/SystemRoleProvider.cs`
   - EF implementation: query UserRoles JOIN Roles WHERE IsSystemRole=true, lấy max RoleLevel
   - Chuyển đổi level → SystemRoleKind

3. `UnitTest/Authorization/SystemRoleEngineTests.cs`
   - 19 test cases bao phủ DEC-ARC-007

### Sửa đổi

4. `frameworks/Platform.Authorization/Services/AuthorizationEngine.cs`
   - Thêm `ISystemRoleProvider?` (optional, backward-compatible)
   - `HasPermissionAsync`: system role → return true
   - `EvaluatePoliciesAsync`: system role → `EvaluateSystemRoleAbacAsync`
   - `AuthorizeAsync`: system role → RBAC pass + ABAC theo level
   - `EvaluateSystemRoleAbacAsync`: Admin=Allow bypass, TenantAdmin/OrgAdmin=evaluate seeded policy

5. `frameworks/Platform.Authorization/Services/DataScopeFilter.cs`
   - Thêm `ISystemRoleProvider?` (optional, backward-compatible)
   - `BuildPredicateAsync`: system role → `BuildSystemRolePredicateAsync`
   - `BuildSystemRolePredicateAsync`: Admin=null, TenantAdmin=SAME_TENANT predicate, OrgAdmin=SAME_ORG predicate

6. `frameworks/Platform.Authorization.EntityFramework/HostApplicationBuilderExtension.cs`
   - Thêm `services.AddScoped<ISystemRoleProvider, SystemRoleProvider>()`

## Bằng chứng

### Build

```
Build succeeded.
    0 Error(s)
```

(Sample.csproj có warning NU1903 từ package cũ — không liên quan.)

### Test — Authorization suite (178 tests)

```
Passed!  - Failed:     0, Passed:   178, Skipped:     0, Total:   178, Duration: 1 s
```

### Test — System role tests chi tiết (19 tests)

```
Passed DEC-ARC-007: Admin → HasPermission returns true for any permission
Passed DEC-ARC-007: Admin → ABAC bypass — sees any org, any tenant
Passed DEC-ARC-007: Admin → AuthorizeAsync true even for other tenant's resource
Passed DEC-ARC-007: Admin → DataScopeFilter returns null (no filter)
Passed DEC-ARC-007: Admin AuthorizeAsync without resource returns true
Passed DEC-ARC-007: TenantAdmin → HasPermission true for any permission
Passed DEC-ARC-007: TenantAdmin → ABAC = SameTenant — same tenant allowed
Passed DEC-ARC-007: TenantAdmin → ABAC = SameTenant — other tenant denied
Passed DEC-ARC-007: TenantAdmin → DataScopeFilter predicate filters by TenantId
Passed DEC-ARC-007: OrgAdmin → HasPermission true for any permission
Passed DEC-ARC-007: OrgAdmin → ABAC = SameOrg — same org allowed
Passed DEC-ARC-007: OrgAdmin → ABAC = SameOrg — other org denied
Passed DEC-ARC-007: OrgAdmin → DataScopeFilter predicate filters by OrgId
Passed DEC-ARC-007: User with both Admin + TenantAdmin → Admin wins (bypass)
Passed DEC-ARC-007: User with TenantAdmin + OrgAdmin → TenantAdmin wins
Passed DEC-ARC-007: Business role (no system role) → standard RBAC/ABAC
Passed DEC-ARC-007: SystemRoleProvider resolves highest system role
Passed DEC-ARC-007: OrgAdmin AuthorizeAsync same org returns true
Passed IsSystemRoleAsync reflects the seeded flag
Total tests: 19 — Passed: 19
```

### Backward compatibility

- `ISystemRoleProvider?` là optional parameter (default null) trong constructor của `AuthorizationEngine` và `DataScopeFilter`
- Khi null, engine/filter hoạt động đúng như trước (fall through đến logic RBAC/ABAC thông thường)
- Existing tests (160 tests cũ) vẫn pass vì chúng tạo engine/filter không có ISystemRoleProvider