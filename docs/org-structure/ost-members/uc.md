---
id: OST-UC-009
title: Gán thành viên vào đơn vị
traces:
  satisfies:
    - OST-BR-016
---

# OST-UC-009 — Gán thành viên vào đơn vị

- Actor: Quản trị Org
- Mục tiêu: Gán người dùng vào một đơn vị với chức vụ, ngạch, chức danh — để biết ai thuộc phòng ban nào, làm gì
- Điều kiện trước: Đơn vị tồn tại; người dùng tồn tại trong Org; danh mục chức vụ và ngạch đã có
- Luồng chính:
  1. Quản trị chọn đơn vị, bấm thêm thành viên
  2. Chọn người dùng, chức vụ, ngạch; chức danh tuỳ chọn
  3. Hệ thống gán thành viên; có thể sửa thông tin hoặc vô hiệu hoá sau
- Luồng lỗi: `TBD`
- Luật liên quan: `OST-BR-016`
