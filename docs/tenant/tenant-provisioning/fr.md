---
id: TEN-FR-001
kind: fr
module: TEN
feature: tenant-provisioning
status: draft
traces:
  refines:
    - TEN-UC-001
    - TEN-UC-002
  satisfies:
    - TEN-AC-001
    - TEN-AC-002
    - TEN-AC-003
    - TEN-AC-004
    - TEN-AC-005
    - TEN-AC-006
    - TEN-AC-007
    - TEN-AC-008
    - TEN-AC-009
---

## TEN-FR-001 — Tạo tenant `[REVIEW]`

- Để làm gì: Mở một tenant mới (tenant gốc hoặc chi nhánh), kèm tài khoản quản trị đầu tiên để có người vào dựng tiếp.
- Ai dùng: Đội vận hành (tạo ở mọi nhánh) · Quản trị tenant (tạo chi nhánh trong nhánh của mình)
- Use case: `TEN-UC-001` — Đội vận hành mở tenant mới. `TEN-UC-002` — Quản trị tenant tự mở chi nhánh.
- Luật đi kèm: `TEN-BR-001` (mã duy nhất), `TEN-BR-002` (tối đa 1 cha, không vòng), `TEN-BR-004` (kèm admin đầu tiên), `TEN-BR-008` (không tạo khi đang khoá), `TEN-BR-010` (quản trị tenant tự tạo trong nhánh mình)
