# 09 — Review backend CAT module

## Bằng chứng

- **Ngày review:** 2026-12-05
- **Phạm vi:** 15 file trong `modules/catalog/` (Contracts, Domain, EntityFramework, Api) + DI registration + Sample host wiring
- **Build:** `dotnet build` — 0 error, 44 warning (không liên quan CAT)
- **Test:** `dotnet test --filter Catalog` — 161 passed, 0 failed, 0 skipped
- **Checklist:** `own-backend-code` (rủi-ro-production, checklist-dotnet, đúng-layer, dùng-platform-trước)

## Findings

| # | Mức | Vị trí | Tiêu chí | AC | Góp ý | Đề xuất |
|---|---|---|---|---|---|---|
| 1 | phải sửa | modules/catalog/Platform.Catalog/CatalogWriteService.cs + modules/catalog/Platform.Catalog.Api/Controllers/CatalogController.cs | rủi-ro-production | gap AC | Không có lời gọi `SaveChangesAsync` ở bất kỳ đâu trong pipeline write. `CatalogWriteService` chỉ gọi `_db.CatalogItems.Add()` / sửa entity trên change tracker, nhưng không gọi `SaveChanges`. Controller cũng không inject `IUnitOfWork` và không gọi save. So với pattern `OrgManager` (gọi `_store.SaveChangesAsync()` trong domain service) và Sample controllers (gọi `uow.SaveChangesAsync()` trước khi return), CAT thiếu bước persist. Kết quả: **mọi write operation (create/update/delete/override/revert/hide/deactivate) trả OK nhưng dữ liệu không bao giờ được ghi xuống database**. Unit test pass vì dùng EF InMemory — tracked entity hiện diện ngay trên DbSet mà không cần SaveChanges. | Thêm `Task SaveChangesAsync(CancellationToken)` vào `ICatalogDbContext` (giống `IOrgStore.SaveChangesAsync`) và gọi trong `CatalogWriteService` sau mỗi mutation, hoặc inject `ISampleMasterUnitOfWork` trong controller và gọi `SaveChangesAsync` sau mỗi write action |
| 2 | phải sửa | modules/catalog/Platform.Catalog/CatalogCacheService.cs#InvalidateAsync | rủi-ro-production | gap AC | `CatalogCacheService.InvalidateAsync` tồn tại nhưng **không bao giờ được gọi** bởi write service hay controller. Khi finding #1 được sửa (data persist thật), reader vẫn nhận data cũ từ cache đến khi TTL hết hạn. Thêm nữa, `InvalidateAsync` hiện chỉ clear đúng key `(groupCode, tenantId, orgId)` — SAD §7 yêu cầu cascading: sửa System → clear tất cả Tenant+Org; sửa Tenant → clear tất cả Org cùng tenant. | (a) Gọi `InvalidateAsync` sau mỗi write operation. (b) Mở rộng `InvalidateAsync` để cascading theo SAD §7 — ít nhất clear pattern `catalog:{groupCode}:*` khi sửa System scope, và clear `catalog:{groupCode}:{tenantId}:*` khi sửa Tenant scope |
| 3 | phải sửa | modules/catalog/Platform.Catalog.Api/Controllers/CatalogController.cs#UpdateItem | rủi-ro-production | gap AC | `UpdateItemRequest` không có field `ParentItemId` (inter-group parent). Controller map sang `UpdateCatalogItemInput` nên `ParentItemId` default = `null`. `UpdateItemAsync` gán `entity.ParentItemId = input.ParentItemId` → luôn clear inter-group parent. Với seed data: JOB_STEP items trỏ JOB_GRADE qua `ParentItemId`, khi update bất kỳ field nào (name, sortOrder) sẽ **mất link inter-group**. | Hoặc (a) không gán `ParentItemId` trong `UpdateItemAsync` — coi inter-group parent là immutable sau khi tạo (giống Code); hoặc (b) thêm `ParentItemId` vào `UpdateItemRequest` |
| 4 | nên sửa | modules/catalog/Platform.Catalog/CatalogWriteService.cs#OverrideItemAsync | checklist-dotnet | CAT-AC-022 | `OverrideItemAsync` nhận `ParentInGroupItemId` nhưng **không gọi** `_cycleValidator.EnsureNoCycleAsync`. Override thay đổi parent trong group có thể tạo vòng lặp trong cây effective. `CycleValidator` xử lý đúng (xét override khi walk tree) nhưng không được invoke từ write path override. `CreateItemAsync` và `UpdateItemAsync` đều gọi cycle check; `OverrideItemAsync` bỏ sót. | Thêm `_cycleValidator.EnsureNoCycleAsync` khi `input.ParentInGroupItemId` khác null, cùng pattern `UpdateItemAsync` dòng 206-215 |
| 5 | ghi chú | modules/catalog/Platform.Catalog.Api/CatalogHttpModels.cs#OverrideItemRequest | checklist-dotnet | — | `OverrideItemRequest.IsHidden` tồn tại nhưng controller không map sang `OverrideCatalogItemInput` (cũng không có `IsHidden`). Hide là action riêng qua endpoint `/hide`. Field thừa gây nhầm lẫn trên Swagger — consumer nghĩ có thể set `isHidden` qua override. | Xoá `IsHidden` khỏi `OverrideItemRequest` |

## Điểm tốt

- **Layer dependency đúng chiều**: Contracts không reference internal; Domain chỉ reference Contracts; EF reference Domain; Api reference Domain + Contracts. Không có vòng.
- **Merge algorithm** (CatalogMergeService) đúng 5 bước SAD §5: query by scope → group by code → highest priority wins, effectiveId = broadest → parent resolution → filter hidden, keep inactive.
- **Error codes** đúng format Platform 5 chữ số (`97201`–`97214`), dải `97xxx` không trùng module khác, class `CatalogErrorCode` implement `IErrorCode`.
- **CancellationToken** truyền xuyên suốt từ controller → service → EF query.
- **ConfigureAwait(false)** nhất quán trong library code.
- **Partial unique indexes** 3 scope tier đúng SAD §3 — System, Tenant, Org.
- **Seed data** fixed GUID reproducible, 5 group System + items đúng CAT-BR-032/033.
- **Scope resolution** từ token (ResolveScope → AccessTokenRealm.IsPlatform) — không để scope trong request body.
- **Validation đầy đủ**: unique constraint, isSystem protection, cycle check, usage guard, hide-with-children check.
- **CatalogUsageGuard** pattern đúng (IEnumerable<ICatalogUsageChecker>, gọi hết, bất kỳ trả true → ConflictException).

## Verdict

**Đề xuất kết luận: chưa đạt** — còn 3 góp ý phải sửa (#1 SaveChanges, #2 cache invalidation, #3 ParentItemId cleared on update). Người duyệt ký.
