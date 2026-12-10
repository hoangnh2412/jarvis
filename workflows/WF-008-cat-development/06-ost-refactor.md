# Bước 06 — Refactor OST: xoá entity cũ, inject ICatalogReader

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 04-api, 05-unit-test |

## Bằng chứng

- `dotnet build Platform.sln` — 0 errors, 4 warnings (pre-existing)
- `dotnet test --filter OrgStructure` — 43 passed
- `dotnet test --filter Catalog` — 161 passed
- `grep` tất cả type cũ → 0 matches

## Output

**11 file xoá:** IJobTitleEntity, OrgStructureCatalogOptions, OrgStructureCatalogExtensions, OrgNamedCatalogServices, OrgUnitTypeService, JobTitle/JobGrade/JobPosition/OrgUnitType host entities, OrgUnitTypeServiceTests

**17 file sửa:** IOrgStructureStore (3 params), IOrgStructureManager (bỏ job title CRUD), OrgStructureManager, OrgStructureStore, OrgStructureController (10 endpoint xoá), PlatformTenantDbContext (bỏ catalog mapping), PlatformHostExtensions, CatalogEntities (giữ Member+LegalEntity), tests

**Giữ:** IPositionEntity — entity structural (org chart position), không phải catalog

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| `dotnet build` exit 0, không reference entity cũ | ✅ grep 0 matches |
| `dotnet test` xanh | ✅ 204 passed |
| OST controller không còn endpoint danh mục cũ | ✅ 10 endpoint xoá |
| Mapping SAD §8.2 đầy đủ | ✅ 5/5 dòng done |
