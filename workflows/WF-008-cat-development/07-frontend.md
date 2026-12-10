# Bước 07 — Frontend: CAT module + OST chuyển CAT API

| Mục | Giá trị |
|-----|---------|
| Owner | frontend-developer |
| Status | done |
| Phụ thuộc | 04-api |

## Bằng chứng

`tsc --noEmit` pass cho cả `modules/catalog/frontend/` và `modules/orgstructure/frontend/`.

## Output

**Tạo mới: `modules/catalog/frontend/` (`@platform/catalog`)**

| File | Nội dung |
|------|---------|
| `src/http.ts` | HTTP wrapper + Jarvis envelope unwrap |
| `src/types/index.ts` | EffectiveCatalogGroup, EffectiveCatalogItem, input types |
| `src/services/catalog.ts` | 11 API functions matching CatalogController |
| `src/index.ts` | Barrel exports |

**Sửa: OST frontend**

| File | Thay đổi |
|------|---------|
| `services/orgStructure.ts` | 7 functions rewired từ `/org-structure/*` → `/catalogs/*`. Types + functions giữ nhưng đánh `@deprecated` |
| `pages/UnitTypesManagerDialog.tsx` | update/delete dùng `code` thay `id` (CAT API dùng code) |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Màn hình CAT service layer | ✅ 11 API functions |
| OST frontend gọi CAT API thay endpoint cũ | ✅ 7 functions rewired |
| tsc pass | ✅ |
