# Bước 04 — API controller + DI + Host wiring

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 03-domain-logic |

## Bằng chứng

`dotnet build Platform.sln` — 0 errors.

## Output

| File | Nội dung |
|------|---------|
| `Platform.Catalog.Api/Controllers/CatalogController.cs` | 11 endpoints: 7 CRUD + 4 actions (override/revert/hide/deactivate). Scope: Platform→System, App→Tenant/Org |
| `Platform.Catalog.Api/CatalogHttpModels.cs` | CreateGroup/UpdateGroup/CreateItem/UpdateItem/OverrideItem request models |
| `Platform.Catalog.Api/CatalogApiExtensions.cs` | AddCatalogApi() — register controller assembly |
| `Sample/Persistence/SampleMasterDbContext.cs` | ICatalogDbContext, DbSets, ApplyPlatformCatalog() |
| `Sample/Extensions/SampleCatalogExtensions.cs` | AddSampleCatalog() wiring |
| `Sample/Extensions/SampleApplicationServicesExtensions.cs` | builder.AddSampleCatalog() |
| `Sample/Sample.csproj` | 4 project references CAT |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| 7+ endpoint theo SAD §4.1 | ✅ 11 endpoints (7 CRUD + 4 actions) |
| Scope từ token + header | ✅ AccessTokenRealm.IsPlatform → System; ICurrentTenant/Org → Tenant/Org |
| Sample host wired | ✅ SampleMasterDbContext + SampleCatalogExtensions |
| `dotnet build` exit 0 | ✅ |
