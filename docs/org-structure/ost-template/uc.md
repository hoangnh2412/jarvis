---
id: OST-UC-010
title: Áp mẫu cơ cấu
traces:
  satisfies:
    - OST-BR-017
---

# OST-UC-010 — Áp mẫu cơ cấu

- Actor: Quản trị Org
- Mục tiêu: Dựng cơ cấu nhanh từ mẫu có sẵn thay vì tạo từng đơn vị
- Điều kiện trước: Org tồn tại, không khoá
- Luồng chính:
  1. Quản trị chọn mẫu (ví dụ "Công ty sản xuất"), đặt tên đơn vị gốc
  2. Hệ thống hiển thị danh sách đơn vị sẽ tạo (xem trước)
  3. Quản trị xác nhận → hệ thống tạo toàn bộ đơn vị theo mẫu
- Luồng lỗi: Mã đơn vị trong mẫu trùng với đơn vị đã có → `TBD`
- Luật liên quan: `OST-BR-017`
