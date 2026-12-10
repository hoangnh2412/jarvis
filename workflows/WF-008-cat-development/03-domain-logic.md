# Bước 03 — Domain logic: merge, validation, cache

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Skill | minipower-backend-convention-dotnet |
| Phụ thuộc | 02-entity-migration |

## Bằng chứng

`dotnet build Platform.sln` — 0 errors, 6 pre-existing warnings.

## Output

| File | Nội dung |
|------|---------|
| `CatalogErrorCode.cs` | Error codes 98601-98614 (IErrorCode pattern) |
| `CatalogMergeService.cs` | ICatalogReader implementation — merge 5 bước (SAD §5): scope query → group by Code → effectiveId → resolve parent → filter hidden |
| `CycleValidator.cs` | Chống vòng lặp intra-group (MaxDepth=64, pattern TenantManager.EnsureParentAsync) |
| `CatalogUsageGuard.cs` | Gọi ICatalogUsageChecker trước hide/deactivate/delete → ConflictException nếu in-use |
| `CatalogWriteService.cs` | ICatalogWriter: CRUD group/item + OverrideItem + RevertOverride + HideItem + DeactivateItem |
| `CatalogCacheService.cs` | Decorator over MergeService, cache key `catalog:{groupCode}:{tenantId}:{orgId}`, InvalidateAsync |
| `CatalogServiceExtensions.cs` | DI: ICatalogReader→CacheService(MergeService), ICatalogWriter→WriteService |
| `ICatalogWriter.cs` | Input models: CreateGroup/UpdateGroup/CreateItem/UpdateItem/OverrideItem |

## BR enforced

| BR | Nơi enforce |
|----|------------|
| CAT-BR-009 | MergeService: effectiveId = broadest scope Id |
| CAT-BR-013 | WriteService + UsageGuard: usage check before delete |
| CAT-BR-015 | WriteService.HideItemAsync: check no children |
| CAT-BR-019 | WriteService.CreateGroupAsync: 1-level parentGroupCode |
| CAT-BR-022 | CycleValidator: ancestor chain walk |
| CAT-BR-023 | MergeService: override parent if set, else base |
| CAT-BR-026 | WriteService: code immutable |
| CAT-BR-032 | WriteService: cannot delete isSystem |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Merge logic 5 bước theo SAD §5 | ✅ |
| Override: shadow row, consumer nhận Id gốc (CAT-BR-009) | ✅ |
| Cycle check (CAT-BR-022) | ✅ |
| Usage check ICatalogUsageChecker (CAT-BR-029) | ✅ |
| Cache invalidation khi write | ✅ |
| `dotnet build` exit 0 | ✅ |
