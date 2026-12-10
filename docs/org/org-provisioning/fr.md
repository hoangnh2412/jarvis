---
id: ORG-FR-001
kind: FR
module: ORG
feature: org-provisioning
title: Tạo tổ chức
priority: Must
traces:
  satisfies:
    - ORG-AC-001
    - ORG-AC-002
    - ORG-AC-003
    - ORG-AC-004
    - ORG-AC-005
    - ORG-AC-006
    - ORG-AC-007
    - ORG-AC-008
    - ORG-AC-009
    - ORG-AC-010
  refines:
    - ORG-UC-001
    - ORG-UC-006
---

# ORG-FR-001 — Tạo tổ chức `[REVIEW]`

- Để làm gì: Mở đơn vị kinh doanh mới trong một tenant, kèm tài khoản quản trị đầu tiên để có người vào dựng tiếp.
- Ai dùng: Đội vận hành (tạo ở mọi tenant) · Quản trị tenant (tạo trong nhánh tenant mình)
- Use case: `ORG-UC-001` — Đội vận hành tạo. `ORG-UC-006` — Quản trị tenant tạo.
- Luật đi kèm: `ORG-BR-002` (mã duy nhất trong tenant), `ORG-BR-003` (tối đa 1 cha cùng tenant, không vòng), `ORG-BR-004` (kèm admin đầu tiên), `ORG-BR-005` (không tạo khi tenant khoá), `ORG-BR-006` (không tạo khi Org cha khoá)

## Việc còn mở

- Phần quản trị tenant tự tạo: code chưa hỗ trợ (doc-debt #6).
