---
id: SET-FR-001
kind: FR
module: SET
feature: setting-ui
title: Giao diện cài đặt
priority: Must
traces:
  refines: [SET-UC-001, SET-UC-002, SET-UC-005]
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-001 — Xem danh sách nhóm cài đặt `[OK]`

- Để làm gì: Hiển thị danh sách nhóm (menu / tab) để người dùng chọn nhóm muốn xem hoặc sửa.
- Ai dùng: Đội vận hành (site Platform) · Admin tenant (site Tenant) · Người dùng Org có quyền
- Use case: `SET-UC-001`, `SET-UC-002`, `SET-UC-005`
- Luật đi kèm: `SET-BR-002` (mỗi mục thuộc một nhóm, nhóm có tên, mô tả, thứ tự)

## SET-FR-002 — Xem form cài đặt theo nhóm `[OK]`

- Để làm gì: Hiển thị tất cả mục trong một nhóm dưới dạng form: mỗi mục có nhãn, mô tả, ô nhập đúng kiểu (văn bản, combobox, bật/tắt, mật khẩu…) và giá trị hiện tại hoặc giá trị kế thừa từ phạm vi trên hoặc giá trị mặc định (`SET-BR-015`).
- Ai dùng: Đội vận hành (site Platform) · Admin tenant (site Tenant) · Người dùng Org có quyền
- Use case: `SET-UC-001`, `SET-UC-002`, `SET-UC-005`
- Luật đi kèm: `SET-BR-002` (nhóm), `SET-BR-004` (chỉ mục đã khai báo), `SET-BR-005` (kiểu giá trị quyết định ô nhập), `SET-BR-006` (giá trị mặc định), `SET-BR-013` (ràng buộc / danh sách lựa chọn), `SET-BR-015` (kế thừa phạm vi)
