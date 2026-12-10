---
kind: FR
module: SET
feature: setting-persistence
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-003 — Lưu cài đặt theo nhóm `[OK]`

- Để làm gì: Lưu giá trị nhiều mục trong cùng nhóm bằng một thao tác (nhấn Lưu trên form nhóm). Mục chưa có giá trị thì tạo mới; mục đã có thì cập nhật.
- Ai dùng: Đội vận hành (site Platform) · Admin tenant (site Tenant) · Người dùng Org có quyền
- Use case: `SET-UC-001`, `SET-UC-002`, `SET-UC-005`
- Luật đi kèm: `SET-BR-004` (mục phải đã khai báo), `SET-BR-007` (mục chỉ đọc — chỉ admin sửa được), `SET-BR-008` (nhạy cảm mã hoá khi lưu), `SET-BR-009` (nhạy cảm không lưu rỗng), `SET-BR-010` (lưu nhiều mục cùng nhóm), `SET-BR-012` (kiểm tra giá trị theo kiểu), `SET-BR-016` (quyền theo phạm vi)

## SET-FR-005 — Cập nhật một mục cài đặt `[OK]`

- Để làm gì: Sửa giá trị một mục cài đặt đơn lẻ (không qua form nhóm).
- Ai dùng: Đội vận hành · Admin tenant · Người dùng Org có quyền
- Use case: `SET-UC-001`, `SET-UC-002`, `SET-UC-005`
- Luật đi kèm: `SET-BR-004` (mã phải đã khai báo), `SET-BR-007` (chỉ đọc — chỉ admin sửa được), `SET-BR-008` (mã hoá), `SET-BR-009` (nhạy cảm không rỗng), `SET-BR-012` (kiểm tra giá trị), `SET-BR-016` (quyền theo phạm vi)

## SET-FR-006 — Xoá giá trị một mục cài đặt `[OK]`

- Để làm gì: Xoá bản ghi giá trị đã lưu, mục trở về giá trị kế thừa từ phạm vi trên hoặc giá trị mặc định (`SET-BR-015`).
- Ai dùng: Đội vận hành · Admin tenant · Người dùng Org có quyền
- Use case: `SET-UC-001`, `SET-UC-002`, `SET-UC-005`
- Luật đi kèm: `SET-BR-004` (mã phải đã khai báo), `SET-BR-007` (chỉ đọc — chỉ admin xoá được), `SET-BR-016` (quyền theo phạm vi)
