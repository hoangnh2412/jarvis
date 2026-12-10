---
id: OST-FR-006
kind: FR
module: OST
feature: ost-catalogs
title: Danh mục hỗ trợ — satellite loại đơn vị
priority: Must
traces:
  refines: [OST-UC-006]
---

# Danh mục hỗ trợ — Chức năng

> CRUD danh mục (nhóm, mục, override) do module **CAT** quản lý — xem [FR cat-management](../../catalog/cat-management/fr.md). Feature này chỉ ghi FR riêng OST.

## OST-FR-006 — Quản lý biểu tượng loại đơn vị (satellite)

- Để làm gì: Cho quản trị Org gắn biểu tượng (icon) và màu cho loại đơn vị (group `UNIT_TYPE` trong CAT). Dữ liệu này phục vụ UI cây đơn vị, nằm trong bảng satellite riêng OST — không sửa CatalogItem.
- Ai dùng: Quản trị Org
- Use case: `OST-UC-006`
- Luật đi kèm: `OST-BR-009` (loại đơn vị tham chiếu CAT + satellite), `CAT-BR-031` (extension field → satellite table tại consumer)

## ~~OST-FR-007 — Quản lý chức danh~~ → deprecated

> Chuyển hoàn toàn sang module CAT. Xem [CAT-FR-002](../../catalog/cat-management/fr.md) (CRUD mục danh mục). DEC-REQ-009.
