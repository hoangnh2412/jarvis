---
id: OST-UC-004
title: Vô hiệu hoá / kích hoạt đơn vị
traces:
  satisfies:
    - OST-BR-006
    - OST-BR-007
    - OST-BR-008
---

# OST-UC-004 — Vô hiệu hoá / kích hoạt đơn vị

- Actor: Quản trị Org
- Mục tiêu: Ngừng hoạt động một phòng ban (vô hiệu) hoặc mở lại (kích hoạt), không xoá dữ liệu
- Điều kiện trước: Đơn vị tồn tại
- Luồng chính (vô hiệu hoá):
  1. Quản trị chọn đơn vị, bấm vô hiệu
  2. Hệ thống kiểm tra: nhánh đơn vị (đơn vị + con cháu) không còn vị trí hoạt động → cho phép
- Luồng chính (kích hoạt):
  1. Quản trị chọn đơn vị đã vô hiệu, bấm kích hoạt
  2. Hệ thống kiểm tra: đơn vị cha đang hoạt động → cho phép
- Luồng lỗi:
  - Vô hiệu khi nhánh còn vị trí hoạt động → từ chối, yêu cầu vô hiệu vị trí trước
  - Kích hoạt khi cha đã vô hiệu → từ chối
  - Cố xoá đơn vị → không có chức năng xoá
- Luật liên quan: `OST-BR-006`, `OST-BR-007`, `OST-BR-008`
