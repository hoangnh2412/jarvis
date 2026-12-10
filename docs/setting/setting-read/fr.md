---
id: SET-FR-004
title: Đọc giá trị cài đặt
priority: Must
traces:
  satisfies: [SET-UC-004]
  refines: [SET-BR-001, SET-BR-008, SET-BR-011]
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-004 — Đọc giá trị cài đặt `[OK]`

- Để làm gì: Cho module nghiệp vụ hoặc hệ thống đọc giá trị một mục cài đặt đúng phạm vi (Platform, tenant hoặc Org hiện tại). Nếu phạm vi hiện tại chưa có giá trị, hệ thống kế thừa từ phạm vi trên: Org → tenant → Platform → mặc định (`SET-BR-015`). Giá trị nhạy cảm được giải mã trước khi trả về.
- Ai dùng: Module nghiệp vụ (gọi từ code) · Người dùng (xem giá trị qua giao diện)
- Use case: `SET-UC-004`
- Luật đi kèm: `SET-BR-001` (ba phạm vi), `SET-BR-008` (giải mã khi đọc), `SET-BR-011` (tách biệt theo tenant), `SET-BR-014` (tách biệt theo Org), `SET-BR-015` (kế thừa phạm vi)
