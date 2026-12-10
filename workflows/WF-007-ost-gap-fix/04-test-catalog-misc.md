# WF-007 Bước 04 — Unit test catalog misc (FR-007 happy + Position + List)

**Status:** done
**Output:** `UnitTest/OrgStructure/OrgStructureManagerTests.cs` (+5 test methods)

## Kết quả

Qua `IOrgStructureManager` + `MemoryStore`:

| Test mới | Cover | Trace AC |
|----------|-------|----------|
| `CreateJobTitle_Succeeds` | FR-007 happy path | AC-024 |
| `UpdateJobTitle_Succeeds` | FR-007 update | AC-026 |
| `UpdateJobTitle_DuplicateCode_Rejects` | FR-007 duplicate reject | AC-025 |
| `ListJobTitles_ReturnsAllInOrg` | FR-007 list scoped by Org | AC-024 |
| `CreatePosition_WithJobTitle_Succeeds` | Position + JobTitle | — |
| `CreatePosition_CrossOrg_Rejects` | Position cross-org reject | — |
| `ListPositions_ReturnsAllInOrg` | Position list | — |

**Catalog EF services** (JobGrade, JobPosition seed-on-first-access, LegalEntityProfileService JSON): phụ thuộc `DbContext` — cùng tình trạng với bước 02/03, cần integration test.

## Bằng chứng

```
dotnet test --filter "FullyQualifiedName~UnitTest.OrgStructureCatalog"
Passed! - Failed: 0, Passed: 46, Skipped: 0, Total: 46
```

- 41 → 46 test methods (+5 mới trong bước này)
