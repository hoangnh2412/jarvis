---
id: ORG-FR-002
kind: FR
module: ORG
feature: org-editing
title: Sửa thông tin tổ chức
priority: Must
traces:
  satisfies:
    - ORG-AC-011
  refines:
    - ORG-UC-002
    - ORG-UC-006
---

# ORG-FR-002 — Sửa thông tin tổ chức `[REVIEW]`

- Để làm gì: Cập nhật tên Org khi thay đổi (mã không đổi được).
- Ai dùng: Đội vận hành · Quản trị tenant (nhánh mình)
- Use case: `ORG-UC-002`, `ORG-UC-006`
- Luật đi kèm: `ORG-BR-010` (sửa tên — được; sửa mã, tenant chủ — không; đổi Org cha — `TBD`)

## Việc còn mở

- Đổi Org cha sau khi tạo: `TBD` — chờ chốt (`ORG-BR-010`).
