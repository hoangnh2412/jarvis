---
kind: BR
module: OST
feature: ost-unit-crud
---

# Quản lý đơn vị tổ chức — Luật nghiệp vụ

| ID | Luật |
|---|---|
| `OST-BR-001` | Cơ cấu tổ chức thuộc **một** Org. Mỗi Org có bộ cơ cấu riêng; đơn vị và thành viên của Org này không dùng chung với Org khác. |
| `OST-BR-002` | Mỗi đơn vị có **mã duy nhất** trong Org và một tên hiển thị. |
| `OST-BR-003` | Đơn vị xếp thành **cây**: mỗi đơn vị có tối đa một đơn vị cha; không tạo vòng (con không được làm cha của tổ tiên). Đơn vị không có cha là đơn vị gốc; có thể có nhiều đơn vị gốc trong một Org. |
| `OST-BR-004` | Mỗi đơn vị thuộc một **loại đơn vị** (tham chiếu từ danh mục dùng chung, group `UNIT_TYPE`) và có thể gắn một **hồ sơ doanh nghiệp** (Business Profile, module BPF); hồ sơ phải đang hoạt động (`BPF-BR-003`). |
| `OST-BR-005` | **Di chuyển** đơn vị (đổi cha): chỉ trong cùng Org; đơn vị không được trở thành con/cháu của chính nó; cha mới (nếu có) phải đang hoạt động. |
