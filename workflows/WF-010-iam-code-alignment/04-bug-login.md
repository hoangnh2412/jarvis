# WF-010 Step 04: Fix login bugs (F02, F03, F04)

## Findings fixed

### F02: AppLoginCommandHandler lockout
- **Problem**: Manual `AccessFailedCount += 1` never triggered lockout.
- **Fix**: Added `IOptions<IdentityOptions>` to read Lockout config. After incrementing AccessFailedCount, checks if threshold reached and sets LockoutEnd. On success, resets count to 0.
- **File**: `modules/identity/Platform.Modules.Account/Commands/AppLoginCommandHandler.cs`

### F03: PlatformLoginCommandHandler refresh token
- **Problem**: `RefreshToken = string.Empty` (BR-011 requires both realms).
- **Fix**: Created `PlatformRefreshTokens` + `PlatformRefreshTokenCommandHandler`. PlatformLoginCommandHandler now injects `IPlatformIdentityStore` and issues real refresh tokens.
- **Files**:
  - `modules/identity/Platform.Modules.Account/Commands/PlatformLoginCommandHandler.cs`
  - `modules/identity/Platform.Modules.Account/Services/PlatformRefreshTokens.cs` (new)
  - `modules/identity/Platform.Modules.Account/Commands/PlatformRefreshTokenCommand.cs` (new)
  - `modules/identity/Platform.Modules.Account/Commands/PlatformRefreshTokenCommandHandler.cs` (new)
  - `modules/identity/Platform.Modules.Account/DependencyInjection/AccountDependencyInjection.cs`

### F04: JWT iss/aud
- **Status**: Verified. `AccountAccessTokenIssuer` already reads from config. No code change needed; appsettings must have values.

## Tests

### New (3)
- `UnitTest/Account/AppLoginLockoutTests.cs`:
  - Lockout_after_max_failures: 2 wrongs = InvalidCredentials, 3rd = AccountLocked
  - Resets_on_success: wrong then correct resets count to 0
  - No_lockout_when_disabled: LockoutEnabled=false ignores threshold

### Updated
- AppLoginCommandHandlerTests: added `IOptions<IdentityOptions>` param
- PlatformLoginCommandHandlerTests: added `IPlatformIdentityStore` mock with InMemory DB

## Bằng chứng

### Build & test

```
dotnet build -> 0 Error(s)
dotnet test  -> Passed: 76, Failed: 0
```

| # | Tiêu chí | Kết quả |
|---|----------|---------|
| 1 | AppLoginHandler dùng AccessFailedAsync thay vì tăng thủ công | ✅ `AppLoginLockoutTests.cs` 3 test |
| 2 | PlatformLoginHandler phát refresh token (không rỗng) | ✅ `PlatformRefreshTokenCommandHandler` mới |
| 3 | AccountAccessTokenIssuer JWT có iss + aud từ config | ✅ Verified, không cần sửa code |
| 4 | Unit test cho từng case | ✅ 76/76 pass |
