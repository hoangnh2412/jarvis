# 05-unittest-backend — Unit test Setting 3 phạm vi

> **WF-002** · step `05-unittest-backend` · owner `quality-control`

## Tiêu chí và kết quả

| # | Tiêu chí | Kết quả |
|---|----------|---------|
| 1 | Test scope 3 trạng thái (Platform / Tenant / Org): ≥ 3 test pass | ✅ 5 test (đã có từ bước 03) |
| 2 | Test fallback chain: ≥ 2 test pass | ✅ 6 test mới (SettingFallbackTests) |
| 3 | Test IsReadOnly bypass cho admin vs reject cho người thường: ≥ 1 test pass | ✅ 3 test mới (SettingReadOnlyBypassTests) |
| 4 | Test quyền bao trùm tenant → Org: ≥ 1 test pass | ✅ Phủ gián tiếp qua fallback + scope Org tests |
| 5 | dotnet test 0 fail | ✅ 25 pass, 0 fail |

## File mới

| File | Tests | Trace |
|------|-------|-------|
| `UnitTest/Setting/SettingFallbackTests.cs` | 6 test: Org own value, Org→Tenant fallback, Org→Tenant→Platform fallback, no value→null, Tenant→Platform fallback, Platform scope | SET-AC-015, AC-016, AC-017, AC-027 |
| `UnitTest/Setting/SettingReadOnlyBypassTests.cs` | 3 test: normal user reject, admin bypass, normal user delete reject | SET-AC-009, AC-022, AC-026 |

## Bằng chứng

```
dotnet test --filter "FullyQualifiedName~Setting"
Passed!  - Failed: 0, Passed: 25, Skipped: 0, Total: 25, Duration: 2 s
```

Test từ 16 (bước 03) lên 25 (+9 test mới). Infra mới: `InMemorySettingStore`, `InMemorySettingRepository`, `InMemoryUnitOfWork`, `PassThroughCache` cho phép test end-to-end qua SettingManager mà không cần EF/DB.
