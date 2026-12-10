# WF-004 Bước 05 — Bổ sung unit test module OrgStructure

**Status:** done
**Output:** `UnitTest/OrgStructure/OrgStructureManagerTests.cs`, `UnitTest/OrgStructure/OrgUnitPathFilterTests.cs`

## Kết quả

| File | Test mới | Cover |
|------|----------|-------|
| `OrgStructureManagerTests.cs` | +17 test methods | FR-001 (duplicate code, inactive legal, inactive parent, active legal), FR-002 (rename path, duplicate code), FR-004 (activate with inactive parent, root activate), LegalEntity CRUD (create/update/deactivate guard), JobTitle duplicate, Position create/deactivate |
| `OrgUnitPathFilterTests.cs` (mới) | +14 test (7 theory case `Contains` + 5 null/empty case + 2 `InSubtree` expression) | `OrgUnitPathFilter.Contains` exact/subtree/null, `InSubtree` LINQ expression builder |

Tổng: 8 → 39 test methods (+31).

## Bằng chứng

```
dotnet test UnitTest/ --filter "FullyQualifiedName~UnitTest.OrgStructureCatalog"
Passed!  - Failed: 0, Passed: 39, Skipped: 0, Total: 39, Duration: 464 ms
```

- Chạy 2 lần: lần đầu 39 pass có warning analyzer (xUnit1012, xUnit2029); sửa warning, chạy lại — vẫn 39 pass, 0 fail
- File đã sửa: `UnitTest/OrgStructure/OrgStructureManagerTests.cs` (Edit, +17 test methods), `UnitTest/OrgStructure/OrgUnitPathFilterTests.cs` (Write mới, 14 test methods)
