# Bước 12 — OrgUnit.UnitType string → UnitTypeCatalogItemId Guid

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 11-remove-position |

## Bằng chứng

- `dotnet build Platform.sln` — 0 errors
- `dotnet test --filter OrgStructure` — 39 passed
- `grep 'string UnitType' modules/orgstructure/` — chỉ TemplateNode (giữ string đúng thiết kế)
- Frontend `OrgUnit.unitTypeCatalogItemId: string` ✅

## Output (16 file)

**Entity:** IOrganizationalUnitEntity, OrgUnit — `string UnitType` → `Guid UnitTypeCatalogItemId`
**Models:** Descriptor, CreateInput, UpdateInput, ListQuery — string → Guid
**Controller:** CreateUnitBody, UpdateUnitBody — Guid. TemplateNodeBody — giữ string
**Manager:** validate Guid thay string, template resolve code→Id via map
**EF mapping:** column `unit_type` → `unit_type_catalog_item_id` (uuid)
**Migration:** ADD column uuid, UPDATE mapping code→seed Id, DROP column cũ
**ABAC:** RequestOrgUnitScope, RequestOrgUnitScopeService — Guid
**Consumers:** OrgUserScopeService, OrgUnitMemberService, UserOrgScopeService — `.ToString()`
**Frontend:** OrgUnit, mapUnit, createOrgUnit, updateOrgUnit, OrgStructurePage dropdown
**Tests:** TestUnit, fixtures — Guid

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| `dotnet build` exit 0 | ✅ |
| `dotnet test` xanh | ✅ 39 passed |
| grep 'string UnitType' → chỉ template | ✅ |
| Migration có ALTER + data mapping | ✅ CASE code→seed Guid |
| Frontend unitTypeCatalogItemId: string | ✅ |

## Ghi chú

- Autotest contracts (`org-structure-models.ts`) chưa cập nhật — cần QC sửa `unitType` → `unitTypeCatalogItemId`
