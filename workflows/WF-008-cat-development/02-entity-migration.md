# Bước 02 — Entity + EF mapping + migration + seed

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Skill | minipower-backend-entityframework-dotnet |
| Phụ thuộc | 01-scaffold |

## Bằng chứng

`dotnet build Platform.sln` — 0 errors.

## Output

| File | Nội dung |
|------|---------|
| `Platform.Catalog/CatalogGroupEntity.cs` | Entity: Id, Code, Name, TenantId, OrgId, ParentGroupCode, SortOrder, IsSystem, Metadata (jsonb), IsDeleted, audit |
| `Platform.Catalog/CatalogItemEntity.cs` | Entity: Id, GroupCode, Code, Name, TenantId, OrgId, ParentItemId (inter), ParentInGroupItemId (intra), SortOrder, IsActive, IsHidden, IsSystem, Metadata, IsDeleted, audit |
| `Platform.Catalog.EntityFramework/ICatalogDbContext.cs` | DbSet<CatalogGroupEntity> + DbSet<CatalogItemEntity> |
| `Platform.Catalog.EntityFramework/CatalogDbContextExtensions.cs` | ApplyPlatformCatalog(): snake_case mapping, 3 partial unique index per table, scope + parent indexes, jsonb |
| `Platform.Catalog.EntityFramework/CatalogSeedData.cs` | 5 groups + 20 items (fixed GUIDs): JOB_TITLE 3, JOB_POSITION 6 (hierarchy), JOB_GRADE 3, JOB_STEP 4 (inter-group), UNIT_TYPE 4 |
| `Platform.Catalog.EntityFramework/CatalogEntityFrameworkExtensions.cs` | AddCatalogEntityFramework<TDbContext>() DI extension |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Entity đúng ERD SAD §3 | ✅ CatalogGroupEntity + CatalogItemEntity |
| Partial unique index 3 scope level | ✅ 3 index per table (System, Tenant, Org) |
| Seed 5 group + items | ✅ 20 items, hierarchy JOB_POSITION, inter-group JOB_STEP |
| `dotnet build` exit 0 | ✅ |
