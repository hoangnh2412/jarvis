# Bước 00 — Prototype React màn hình CAT admin

| Mục | Giá trị |
|-----|---------|
| Owner | designer |
| Status | done |
| Skill | minipower-design-prototype-react |

## Output

| File | Nội dung |
|------|---------|
| `design/_shared/prototype-app/src/pages/catalog/mock.ts` | 5 group seed, hierarchy, override examples, merge algorithm, CRUD + localStorage |
| `design/_shared/prototype-app/src/pages/CatalogPrototypePage.tsx` | UC-001→009, FR-001→011. Scope selector, group list, item tree, override/hide/revert, error toast |
| `design/_shared/prototype-app/src/App.tsx` | Route `/catalogs` |
| `design/_shared/prototype-app/src/app/navigation.ts` | Nav item "Danh mục" (BookOpen icon) |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Danh sách group, CRUD items, scope selector, override, ẩn/vô hiệu, revert, hierarchy tree | ✅ |
| Mock data: 5 group seed + items mẫu với hierarchy | ✅ JOB_POSITION: TGĐ→GĐ→PGĐ, TP→PP, NV |
| Trạng thái: override/hidden/inactive/lỗi ẩn có con | ✅ GĐ override, PGĐ hidden, error toast |
| Component @platform/core (PrimeReact), không HTML thuần | ✅ |
| Không gọi API — 100% mock + localStorage | ✅ |

## Bằng chứng

Prototype chạy tại `http://localhost:5199/catalogs` — 7 screenshots chụp bằng Playwright.

## Screenshots

| File | Mô tả |
|------|-------|
| [screenshots/01-catalog-groups.png](screenshots/01-catalog-groups.png) | Danh sách 5 group seed + scope selector (Org) |
| [screenshots/02-catalog-items-tree.png](screenshots/02-catalog-items-tree.png) | Chọn JOB_POSITION → cây hierarchy TGĐ→GĐ ĐH→TP→PP, NV. GĐ override hiển thị "Giám đốc ĐH" + icon override/revert |
| [screenshots/04-catalog-create-item-dialog.png](screenshots/04-catalog-create-item-dialog.png) | Dialog tạo mục: mã, tên, mục cha (intra-group dropdown), thứ tự |
| [screenshots/05-catalog-system-scope.png](screenshots/05-catalog-system-scope.png) | Chuyển scope System — cùng 5 group, hiển thị scope khác |
| [screenshots/06-catalog-unit-type-extension.png](screenshots/06-catalog-unit-type-extension.png) | UNIT_TYPE với cột Mở rộng — icon + color satellite cho mỗi loại đơn vị (D5, CAT-BR-031) |
| [screenshots/07-catalog-extension-dialog.png](screenshots/07-catalog-extension-dialog.png) | Dialog mở rộng: chọn Icon (14 cho phép) + Color (12 màu) + xem trước. Consumer module sở hữu |
