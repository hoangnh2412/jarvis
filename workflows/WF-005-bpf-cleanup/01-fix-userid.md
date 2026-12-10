# Step 01 — userId lấy từ ICurrentUser thay Guid.Empty

**Commit:** `45fcd92` — `fix(bpf): WF-005 step 01 — userId từ ICurrentUser thay Guid.Empty`

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | SaveAsync truyền userId thật (không còn Guid.Empty) | ✅ | Diff: `OrgProfileService` inject `ICurrentUser<CurrentUserInfo>`, resolve `user?.UserId ?? Guid.Empty` thay vì hard-coded `Guid.Empty` |
| 2 | Unit test OrgProfile vẫn xanh | ✅ | Commit message: "dotnet test OrgProfile 8/8 passed" |
| 3 | `dotnet build` exit 0 | ✅ | Commit message: "dotnet build 0 error" |

## Thay đổi (từ `git show --stat 45fcd92`)

| File | Mô tả |
|------|-------|
| `modules/orgprofile/.../OrgProfileModels.cs` | Inject `ICurrentUser<CurrentUserInfo>`, resolve userId |
| `modules/orgprofile/.../Platform.Modules.OrgProfile.csproj` | Thêm reference `Platform.Authentication` |
| `UnitTest/OrgProfile/OrgProfileLimitsTests.cs` | Thêm `StubCurrentUser` |
| `UnitTest/OrgProfile/OrgProfileTests.cs` | Thêm `StubCurrentUser` |
| `modules/orgstructure/frontend/.../LegalEntitiesManagerDialog.tsx` | Fix FE: `taxId` → `taxCode` (build TS error) |
| `modules/orgstructure/frontend/.../LegalEntityProfileDialog.tsx` | Fix FE: `taxId` → `taxCode` |

## Ghi chú

- Fix FE kèm theo: 2 dialog LegalEntity còn dùng `taxId` cũ gây build error TS sau khi orgStructure.ts đổi sang `taxCode` ở WF-003.
