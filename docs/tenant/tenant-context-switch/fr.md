---
id: TEN-FR-004
kind: fr
module: TEN
feature: tenant-context-switch
status: draft
traces:
  refines:
    - TEN-UC-007
---

# TEN-FR-004 — Chuyển ngữ cảnh sang tenant con / Org của tenant con `[OK]`

- Để làm gì: Cho người dùng tenant cha làm việc tạm thời ở một tenant con hoặc một Org thuộc tenant con, đúng quyền mình có, không cần tài khoản riêng ở đó.
- Ai dùng: Người dùng có vai trò mang quyền "chuyển tenant" và/hoặc "chuyển org"
- Use case: `TEN-UC-007`
- Luật đi kèm: `TEN-BR-009` — **logic và quyền chi tiết thuộc module IAM**, chức năng này chỉ liệt kê ở Tenant vì ảnh hưởng trực tiếp người dùng tenant; nội dung đầy đủ viết ở IAM DOC-06 khi tới lượt (doc-debt #8)
