# WF-007 Bước 06 — Integration test EF cho OrgUnitTypeService + OrgUnitMemberCount

**Status:** done
**Output:** `UnitTest/OrgStructure/OrgUnitTypeServiceTests.cs` (mới), `UnitTest/OrgStructure/OrgUnitMemberCountTests.cs` (mới)

## Kết quả

### OrgUnitTypeServiceTests (8 test) — EF InMemory

| Test | Cover | Trace AC |
|------|-------|----------|
| `Create_And_List_Succeeds` | CRUD happy path | AC-021 |
| `Create_DuplicateCode_Rejects` | Mã trùng → ConflictException | AC-021 |
| `Create_SameCode_DifferentOrg_Succeeds` | Mã trùng khác Org → OK | AC-021 |
| `Delete_NotInUse_Succeeds` | Xoá không có đơn vị dùng | AC-023 |
| `Delete_InUse_Rejects` | Xoá có đơn vị dùng → BadRequestException | AC-023 |
| `Update_Name_Succeeds` | Sửa tên + icon | AC-022 |
| `Update_CodeInUse_Rejects` | Đổi mã khi có đơn vị dùng mã cũ → BadRequestException | AC-022 |
| `List_SeedsDefaults_WhenOrgEmpty` | Seed-on-first-access | AC-021 |

### OrgUnitMemberCountTests (3 test) — EF InMemory

| Test | Cover |
|------|-------|
| `CountByOrg_ReturnsCorrectActiveAndTotal` | 2 active + 1 inactive = count đúng |
| `CountByOrg_MultipleUnits_GroupsCorrectly` | Nhiều đơn vị, group đúng |
| `CountByOrg_EmptyOrg_ReturnsEmpty` | Org trống → danh sách rỗng |

### Shared test infrastructure

- `OrgStructureTestDbContext` — InMemory DbContext, `ApplyPlatformOrgStructure` + `ApplyPlatformOrgCatalog` với Host entities
- `OrgStructureTestContext` — wrapper `IOrgStructureDbContextProvider`, `IAsyncDisposable`

### Chưa test được (ghi nhận)

`OrgUnitMemberService.CreateAsync/UpdateAsync/SetActiveAsync` gọi `RealmUserOperations.SyncOrgClaimsAsync` — class `sealed`, không interface, không virtual → không mock. Cần `UserManager<User>` + `IAppIdentityStore` → quá nặng cho unit test. Cover qua E2E (autotest spec).

## Bằng chứng

```
dotnet test --filter "FullyQualifiedName~UnitTest.OrgStructureCatalog"
Passed! - Failed: 0, Passed: 57, Skipped: 0, Total: 57, Duration: 698 ms
```
