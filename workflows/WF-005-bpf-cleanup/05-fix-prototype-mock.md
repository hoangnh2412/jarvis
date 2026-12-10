# Step 05 — Design prototype mock legalEntityId → businessProfileId

**Commit:** `d2c42d6` — ghi trong commit "Step 05: Design prototype mock legalEntityId → businessProfileId, taxId → taxCode"

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | 0 reference legalEntityId trong design/ | ✅ | `git grep "legalEntityId" d2c42d6 -- "design/"` → 0 kết quả |

## Thay đổi (từ `git diff d2c42d6 -- design/`)

| File | Mô tả |
|------|-------|
| `design/_shared/prototype-app/src/mocks/platformHttpMock.ts` | 40 dòng thay đổi |

Chi tiết:
- `MockUnit.legalEntityId` → `MockUnit.businessProfileId`
- `legalEntities[].taxId` → `legalEntities[].taxCode` (3 chỗ)
- `units[]` array: 6 dòng `legalEntityId: ...` → `businessProfileId: ...`
- Response handler: `legalEntityId` → `businessProfileId` trong mock API responses

## Ghi chú

- Không có runs entry riêng trong workflow.yaml (gộp trong commit steps 02-05)
