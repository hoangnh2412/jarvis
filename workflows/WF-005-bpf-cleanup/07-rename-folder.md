# Step 07 — Rename folder modules/orgprofile/ → modules/businessprofile/

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | Folder đổi tên: modules/businessprofile/, UnitTest/BusinessProfile/ | ✅ | `git mv modules/orgprofile modules/businessprofile` + `git mv UnitTest/OrgProfile UnitTest/BusinessProfile` |
| 2 | .sln reference đúng path mới | ✅ | Platform.sln: `modules\businessprofile\Platform.Modules.OrgProfile\...`, solution folder name `businessprofile` |
| 3 | .csproj ProjectReference path đúng | ✅ | Sample.csproj + UnitTest.csproj: `modules\businessprofile\...` |
| 4 | `dotnet build` exit 0 | ✅ | 0 Error, 44 Warning |
| 5 | `dotnet test --filter BusinessProfile` xanh | ✅ | Passed! 14/14, 0 Failed |

## Thay đổi

- `git mv modules/orgprofile modules/businessprofile`
- `git mv UnitTest/OrgProfile UnitTest/BusinessProfile`
- `Platform.sln`: solution folder `orgprofile` → `businessprofile`, project paths `modules\orgprofile\` → `modules\businessprofile\`
- `Sample/Sample.csproj`: 3 ProjectReference paths cập nhật
- `UnitTest/UnitTest.csproj`: 2 ProjectReference paths cập nhật

## Ghi chú

- Thư mục con bên trong (`Platform.Modules.OrgProfile/`, `Platform.Modules.OrgProfile.EntityFramework/`, `Platform.Modules.OrgProfile.Api/`) giữ nguyên tên — chỉ rename folder cha. Namespace đã đổi sang `BusinessProfile` ở step 06.
