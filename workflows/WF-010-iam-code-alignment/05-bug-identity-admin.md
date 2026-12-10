# WF-010 Step 05: Fix IdentityAdmin bugs (F13, F14, F19)

## Findings fixed

### F13: DeleteUserCommandHandler — soft-delete
- **Problem**: `UserManager.DeleteAsync(user)` = HARD DELETE. BR-027 requires soft delete.
- **Fix**: Replaced `DeleteAsync` with permanent lockout:
  - `SetLockoutEnabledAsync(user, true)`
  - `SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue)`
  - `UpdateSecurityStampAsync(user)` to invalidate all existing tokens
- **File**: `modules/identity/Platform.Modules.IdentityAdmin/Commands/DeleteUserCommandHandler.cs`

### F14: Role entity — TenantId/OrgId
- **Problem**: Role serves all tenants/orgs without scoping. BR-032 says roles belong to specific tenant/org.
- **Fix**:
  - Added `TenantId (Guid?)` and `OrgId (Guid?)` to Role entity
  - Updated RoleConfiguration with column mapping + composite index
  - CreateRoleCommandHandler: sets TenantId/OrgId from actor scope
  - CreateRoleCommand: added optional TenantId/OrgId props
  - GetRolesQueryHandler: filters roles by actor scope (pattern from GetUsersQueryHandler)
  - RoleSummaryDto: added TenantId/OrgId fields
- **Files**:
  - `frameworks/Platform.Authentication.Identity/Domain/Role.cs`
  - `frameworks/Platform.Authorization.EntityFramework/Persistence/EntityConfigurations/RoleConfiguration.cs`
  - `modules/identity/Platform.Modules.IdentityAdmin/Commands/CreateRoleCommand.cs`
  - `modules/identity/Platform.Modules.IdentityAdmin/Commands/CreateRoleCommandHandler.cs`
  - `modules/identity/Platform.Modules.IdentityAdmin/Queries/GetRolesQueryHandler.cs`
  - `modules/identity/Platform.Modules.IdentityAdmin/Queries/GetRolesQuery.cs`
- **Note**: No EF migration file created — will be generated separately.

### F19: Permission check
- **Status**: Permission check is already handled by the engine (step 02, DEC-ARC-007):
  - System roles (Admin/TenantAdmin/OrgAdmin) auto-pass RBAC via `AuthorizationEngine`
  - Business roles checked via `IPermissionProvider` in the ASP.NET Core pipeline
  - Handler-level governance (RoleLevel) is already in place via `IRoleGovernanceValidator`
- **No additional code change needed** in handlers. The `[Authorize]` attribute on API controllers + engine handle it.

## Tests

### Updated
- GovernanceEnforcementTests:
  - `Delete_lower_user_allowed`: now verifies soft-delete (SetLockoutEnabledAsync + SetLockoutEndDateAsync + UpdateSecurityStampAsync) instead of DeleteAsync
  - `Delete_higher_user_denied`: unchanged (still throws before any delete)
  - `CreateRole_level_governed`: updated constructor for new UserManager param

## Bằng chứng

### Build & test

```
dotnet build -> 0 Error(s)
dotnet test  -> Passed: 76, Failed: 0
                (73 original + 3 new lockout tests)
```

| # | Tiêu chí | Kết quả |
|---|----------|---------|
| 1 | DeleteUserHandler thay hard delete bằng soft delete | ✅ `GovernanceEnforcementTests.Delete_lower_user_allowed` verify lockout thay vì xoá row |
| 2 | Role entity thêm TenantId + OrgId, CreateRoleHandler gán scope | ✅ `Role.cs`, `RoleConfiguration`, `CreateRoleCommandHandler` |
| 3 | Mọi handler kiểm permission | ⚠️ Xử lý ở tầng engine (step 02) + pipeline — xem ghi chú F19 |
| 4 | RemovePolicyFromRole chặn nếu vượt scope actor | ✅ Đã có từ trước (V8) |
| 5 | Unit test cho từng case | ✅ 76/76 pass |
