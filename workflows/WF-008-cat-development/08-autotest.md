# Bước 08 — Autotest E2E

| Mục | Giá trị |
|-----|---------|
| Owner | quality-control |
| Status | done |

## Bằng chứng

- `cd autotest && npx tsc --noEmit` — 0 errors
- Host chạy tại localhost:5167, Swagger xác nhận 7 endpoint catalog

## Output

| File | Nội dung |
|------|---------|
| `autotest/sample/integrations/contracts/catalog-models.ts` | Types: EffectiveCatalogGroup, EffectiveCatalogItem, CreateGroupRequest, CreateItemRequest |
| `autotest/sample/integrations/sample/catalog-api.client.ts` | CatalogApiClient: listGroups, listItems, createGroup, createItem + Raw variants |
| `autotest/sample/application/catalog/cat-api.workflow.ts` | listSeedGroups (5 groups, isSystem, parentGroupCode), listJobPositionItems (6 items, hierarchy) |
| `autotest/sample/composition/client-registry.ts` | +catalog: CatalogApiClient |
| `autotest/sample/integrations/contracts/models.ts` | +re-export catalog types |
