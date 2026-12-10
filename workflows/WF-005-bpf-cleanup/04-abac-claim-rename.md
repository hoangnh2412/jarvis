# Step 04 — ABAC claim rename LegalEntityId → BusinessProfileId

**Commit:** `d2c42d6` — ghi trong commit "Step 04: ABAC claim already BusinessProfileId — 0 LegalEntityId remaining"

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | Không còn reference LegalEntityId trong code C# | ✅ | `git grep "LegalEntityId" d2c42d6 -- "frameworks/Platform.Authorization/" "modules/identity/Platform.Modules.IdentityAdmin/"` → 0 kết quả |
| 2 | `dotnet test --filter Authorization` xanh | ✅ | Commit message: "Authorization 160/160 passed" |

## Thay đổi

**Không có thay đổi code.** ABAC claim đã được rename sang `BusinessProfileId` ở WF-003 step 02 (commit `fb5a258` — `feat(bpf,ost): WF-003 step 02 — BPF entity + TaxCode + xoá LegalEntityId`).

Step 04 chỉ **xác nhận** trạng thái hiện tại — không cần sửa thêm.

## Ghi chú

- Tại thời điểm commit, `LegalEntityId` chỉ còn trong:
  - Migration files (`Sample/Migrations/`) — expected, không sửa migration cũ
  - `ILegalEntityEntity.cs` trong OrgStructure — entity interface cũ, ngoài scope step này
  - `modules/identity/frontend/.../policyLimitUi.ts` — FE label, ngoài scope C#
- Không có runs entry riêng trong workflow.yaml (gộp trong commit steps 02-05)
