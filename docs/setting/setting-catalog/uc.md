---
kind: UC
module: SET
feature: setting-catalog
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-UC-003 — Khai báo danh mục cài đặt `[OK]`

- Actor: Nhà phát triển module / sản phẩm xây trên Platform
- Mục tiêu: Đăng ký nhóm và mục cài đặt mới để đội vận hành và admin tenant thấy và sử dụng
- Điều kiện trước: —
- Luồng chính:
  1. Nhà phát triển khai báo nhóm (tên, mô tả, thứ tự) và các mục (mã, kiểu, mặc định, ràng buộc) trong mã nguồn
  2. Khi hệ thống khởi động, danh mục được nạp vào bộ nhớ — sẵn sàng cho form và kiểm tra giá trị
- Luồng lỗi:
  - Mã mục trùng với mục đã khai báo → hệ thống báo lỗi ngay khi khởi động, không hoạt động
- Luật liên quan: `SET-BR-003`, `SET-BR-004`, `SET-BR-005`, `SET-BR-013`
