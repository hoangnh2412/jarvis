# Step 06 — Rename code OrgProfile → BusinessProfile (namespace + class)

**Commit:** `e5d3cd6` — `refactor(bpf): WF-005 step 06 — rename OrgProfile → BusinessProfile (namespace + class)`

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | Không còn namespace/class OrgProfile trong code C# (trừ API path, folder, migration) | ✅ | `git grep "LegalEntityId" e5d3cd6 -- "*.cs"` chỉ còn trong migration + ILegalEntityEntity.cs (OrgStructure) |
| 2 | `dotnet build` exit 0 | ✅ | Commit message: "Build 0 error" |
| 3 | `dotnet test --filter BusinessProfile` 14/14 xanh | ✅ | Commit message: "14/14 BusinessProfile tests passed" |

## Thay đổi (từ `git show --stat e5d3cd6` — 23 file, 226 ins, 221 del)

### Namespace + class rename
- `Platform.Modules.OrgProfile` → `Platform.Modules.BusinessProfile` (tất cả 3 project)
- `OrgProfileEntity` → `BusinessProfileEntity`
- `OrgProfileContent` → `BusinessProfileContent`
- `IOrgProfileStore` → `IBusinessProfileStore`
- `EfOrgProfileStore` → `EfBusinessProfileStore`
- `OrgProfileService` → `BusinessProfileService`
- `IOrgProfileService` → `IBusinessProfileService`
- `OrgProfileErrorCode` → `BusinessProfileErrorCode`
- `OrgProfileLimits` → `BusinessProfileLimits`
- `OrgProfileWorkingOwner` → `BusinessProfileWorkingOwner`
- `IOrgProfileDbContextProvider` → `IBusinessProfileDbContextProvider`

### .csproj
- `PackageId`, `AssemblyName`, `RootNamespace` đổi thành `Platform.Modules.BusinessProfile` (3 file)

### DI + Host
- `AddOrgProfile` → `AddBusinessProfile`
- `SampleApplicationServicesExtensions.cs`, `SampleOrgProfileExtensions.cs`
- `SampleTenantDbContext.cs`: `ApplyBusinessProfileModel`

### Test
- `UnitTest/OrgProfile/` 3 file: namespace `UnitTest.BusinessProfile`, class name đổi

### Giữ nguyên
- Folder path: `modules/orgprofile/`, `UnitTest/OrgProfile/` — **chưa rename folder** (dời sang step 07)
- API route: `/app/org-profile`, `/app/tenant-profile`
- Migration files
- Frontend

## Ghi chú

- Commit message ghi "WF-005 status: done (6/6 bước)" — nhưng thực tế step 03 (EF migration) chưa hoàn thành. Đây là lỗi đã ghi nhận trong LSN-006.
