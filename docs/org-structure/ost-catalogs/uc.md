---
kind: UC
module: OST
feature: ost-catalogs
---

# Danh mục hỗ trợ — Use case

> CRUD danh mục (nhóm, mục, override) do module **CAT** quản lý — xem [UC cat-management](../../catalog/cat-management/uc.md). Feature này chỉ ghi UC riêng OST.

## OST-UC-006 — Quản lý biểu tượng loại đơn vị (satellite)

- Actor: Quản trị Org
- Mục tiêu: Gắn biểu tượng (icon) và màu cho loại đơn vị, phục vụ hiển thị cây cơ cấu
- Điều kiện trước: Mục loại đơn vị đã tồn tại trong CAT (group `UNIT_TYPE`)
- Luồng chính:
  1. Quản trị mở danh mục loại đơn vị → thấy danh sách effective từ CAT
  2. Chọn loại → đặt biểu tượng (từ danh sách cho phép) và màu
  3. Hệ thống lưu vào bảng satellite riêng OST (không sửa CatalogItem)
- Luồng lỗi:
  - Biểu tượng ngoài danh sách cho phép → đưa về mặc định `circle`
- Luật liên quan: `OST-BR-009`, `CAT-BR-031` (satellite table tại consumer)

## ~~OST-UC-007 — Quản lý chức danh~~ → deprecated

> Chuyển hoàn toàn sang module CAT. Xem [CAT-UC-003](../../catalog/cat-management/uc.md) (tạo mục), [CAT-UC-004](../../catalog/cat-management/uc.md) (sửa mục). DEC-REQ-009.
