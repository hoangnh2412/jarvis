---
id: TEN-FR-002
kind: fr
module: TEN
feature: tenant-org-provisioning
status: draft
traces:
  refines:
    - TEN-UC-003
  satisfies:
    - TEN-AC-010
    - TEN-AC-011
    - TEN-AC-012
    - TEN-AC-013
    - TEN-AC-014
---

# TEN-FR-002 — Tạo Org trong tenant `[REVIEW]`

- Để làm gì: Mở một Org mới thuộc tenant đang thao tác, để có nơi lưu dữ liệu nghiệp vụ riêng.
- Ai dùng: Đội vận hành (mọi nhánh) · Quản trị tenant (trong nhánh của mình)
- Use case: `TEN-UC-003` — Quản trị tenant tự mở Org trong nhánh mình.
- Luật đi kèm: `TEN-BR-003` (Org sở hữu dữ liệu), `TEN-BR-008` (không tạo khi đang khoá), `TEN-BR-010` (quản trị tenant tự tạo)
