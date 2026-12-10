---
id: TEN-FR-005
kind: fr
module: TEN
feature: tenant-listing
status: draft
traces:
  satisfies:
    - TEN-AC-026
    - TEN-AC-027
    - TEN-AC-028
    - TEN-AC-029
---

## TEN-FR-005 — Xem danh sách & chi tiết tenant `[REVIEW]`

- Để làm gì: Xem danh sách tenant (lọc theo nhánh mình quản lý, hoặc toàn bộ với Đội vận hành) và xem chi tiết một tenant — cần để chọn tenant cha khi tạo chi nhánh, chọn tenant để khoá/mở khoá, hoặc chọn tenant con khi chuyển ngữ cảnh.
- Ai dùng: Đội vận hành (toàn bộ) · Quản trị tenant (nhánh của mình) · Người dùng có quyền "chuyển tenant" (chỉ để chọn khi chuyển ngữ cảnh, xem `TEN-FR-004`)
- Use case: Chưa có UC riêng — là bước ngầm định bên trong `TEN-UC-001`, `002`, `005`, `006`, `007`
- Luật đi kèm: `TEN-BR-001` (mã, tên hiển thị), `TEN-BR-002` (quan hệ cha-con), `TEN-BR-012` (dữ liệu tách biệt — không hiện tenant khác ngoài phạm vi)
