---
id: OST-UC-011
title: Xem cây cơ cấu và thành viên
traces:
  satisfies:
    - OST-BR-001
---

# OST-UC-011 — Xem cây cơ cấu và thành viên

- Actor: Quản trị Org · Người dùng (xem)
- Mục tiêu: Xem toàn bộ cây phòng ban, pháp nhân gắn kèm, danh sách thành viên từng đơn vị, số lượng thành viên
- Điều kiện trước: Đã chọn Org
- Luồng chính:
  1. Mở trang cơ cấu tổ chức → hiện cây đơn vị, có thể tìm kiếm, thu gọn/mở rộng nhánh
  2. Chọn một đơn vị → xem chi tiết: loại, pháp nhân, danh sách thành viên
  3. Xem cây con (con cháu) của một đơn vị
- Luồng lỗi: —
- Luật liên quan: `OST-BR-001`
