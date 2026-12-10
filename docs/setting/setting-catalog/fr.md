---
id: SET-FR-007
title: Khai báo danh mục cài đặt
priority: Must
traces:
  satisfies: [SET-UC-003]
  refines: [SET-BR-003, SET-BR-004, SET-BR-005, SET-BR-013]
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-007 — Khai báo danh mục cài đặt `[OK]`

- Để làm gì: Cho sản phẩm hoặc module xây trên Platform đăng ký nhóm và mục cài đặt mới. Hệ thống nạp danh mục khi khởi động; mục trùng mã thì báo lỗi ngay, không khởi động được.
- Ai dùng: Nhà phát triển module / sản phẩm
- Use case: `SET-UC-003`
- Luật đi kèm: `SET-BR-003` (mã duy nhất), `SET-BR-004` (khai báo trước), `SET-BR-005` (kiểu giá trị), `SET-BR-013` (ràng buộc / lựa chọn)
