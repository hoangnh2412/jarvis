---
id: OST-UC-008
title: Quản lý vị trí trên sơ đồ
traces:
  satisfies:
    - OST-BR-014
    - OST-BR-015
---

# OST-UC-008 — Quản lý vị trí trên sơ đồ

- Actor: Quản trị Org
- Mục tiêu: Mở vị trí (ô trên sơ đồ tổ chức) trong một đơn vị, gắn chức danh và quan hệ báo cáo
- Điều kiện trước: Đơn vị đang hoạt động
- Luồng chính:
  1. Quản trị chọn đơn vị, tạo vị trí mới
  2. Chọn chức danh (tuỳ chọn) và vị trí báo cáo (cấp trên trực tiếp, tuỳ chọn)
  3. Hệ thống tạo vị trí; có thể sửa hoặc vô hiệu hoá sau
- Luồng lỗi:
  - Đơn vị đã vô hiệu → từ chối tạo vị trí
  - Vị trí báo cáo là chính nó → từ chối
- Luật liên quan: `OST-BR-014`, `OST-BR-015`
