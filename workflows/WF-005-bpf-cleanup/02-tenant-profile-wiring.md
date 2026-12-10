# Step 02 — Tenant profile wiring — GET/PUT /app/tenant-profile

**Commit:** `d2c42d6` — `feat(bpf): WF-005 steps 02-05 — tenant profile + ABAC clean + mock fix`

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | GET /app/tenant-profile trả hồ sơ tenant | ✅ | File tạo: `TenantProfileController.cs` — endpoint GET resolve owner `(OwnerType.Tenant, TenantId)` |
| 2 | PUT /app/tenant-profile upsert hồ sơ tenant | ✅ | File tạo: `TenantProfileController.cs` — endpoint PUT |
| 3 | TaxCode required + unique enforce cho tenant profile | ✅ | Logic kế thừa từ `BusinessProfileService.SaveAsync` (đã có validate TaxCode) |
| 4 | `dotnet build` + `dotnet test` xanh | ✅ | Commit message: "Build 0 error, OrgProfile 12/12" |

## Thay đổi (từ `git show --stat d2c42d6`, phần step 02)

| File | Mô tả |
|------|-------|
| `modules/orgprofile/.../Controllers/TenantProfileController.cs` | **Mới** — GET/PUT /app/tenant-profile, resolve owner = (Tenant, TenantId) |
| `modules/orgprofile/.../Models/TenantProfileResponse.cs` | **Mới** — response model |
| `UnitTest/OrgProfile/TenantProfileTests.cs` | **Mới** — 4 test: GET chưa có hồ sơ, PUT upsert, missing tenant forbidden, route contract |
