---
kind: BR
module: OST
feature: ost-catalogs
---

# Danh mục hỗ trợ — Luật nghiệp vụ

> Danh mục dùng chung (CRUD nhóm, mục, override, phân cấp) do module **CAT** quản lý — xem [BR cat-management](../../catalog/cat-management/br.md). Feature này chỉ ghi luật riêng OST khi tiêu thụ CAT.

| ID | Luật |
|---|---|
| `OST-BR-009` | **Loại đơn vị** tham chiếu từ danh mục dùng chung (module CAT, group `UNIT_TYPE`). OST dùng mục trong group này để phân loại đơn vị (Phòng, Ban, Nhóm, Bộ phận). OST quản lý **bảng mở rộng riêng** (satellite) cho loại đơn vị: biểu tượng (icon), màu — dữ liệu hiển thị cây đơn vị. |
| ~~`OST-BR-013`~~ | ~~Chức danh riêng mỗi Org~~ — **chuyển hoàn toàn sang module CAT** (group `JOB_TITLE`). OST là consumer thuần — tham chiếu Id, không CRUD. Xem `CAT-BR-001`…`CAT-BR-003`. DEC-REQ-009. |
