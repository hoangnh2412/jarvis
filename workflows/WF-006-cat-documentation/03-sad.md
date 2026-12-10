# Bước 03 — SAD thiết kế kỹ thuật module Catalog

| Mục | Giá trị |
|-----|---------|
| Owner | solution-architect |
| Status | done |
| Skill | — (viết trực tiếp từ thảo luận) |
| Phụ thuộc | 01-adr, 02-br |

## Output

- `docs/catalog/cat-core/sad.md` (CAT-CMP-001)

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| ERD: CatalogGroup + CatalogItem schema đầy đủ, partial unique index, satellite pattern | ✅ §3: 2 bảng + 3 partial index mỗi bảng + satellite ví dụ ost_unit_type_ext |
| API: endpoints RESTful, request/response format, scope resolution | ✅ §4: 7 endpoints, response JSON mẫu, scope từ token+header |
| Merge logic: algorithm ListEffectiveItems 5 bước, parent resolution | ✅ §5: 5 bước + ví dụ merge GĐ override |
| Contracts: ICatalogReader, ICatalogWriter, ICatalogUsageChecker interface | ✅ §6: 3 interface với method signature C# |
| Cache: strategy per-org, invalidation, dùng Platform.Caching | ✅ §7: cache key, TTL, pub/sub invalidation |
| Migration: clean cut plan, EF InsertData seed | ✅ §8: 2 migration + bảng code refactor |
| Package structure | ✅ §9: 4 package (Catalog, Contracts, EntityFramework, Api) |
| Dependency graph | ✅ §9: IAM ← ORG ← CAT ← {OST, SET} |
| Trace BR: component trỏ CAT-BR-NNN | ✅ §2 mục tiêu trỏ BR, §4 bảng API trỏ BR |

## Ghi chú

- SAD trace CAT-BR-001, 004, 008, 009, 013, 015, 019, 020, 027, 028, 029, 034.
