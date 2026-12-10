---
id: ORG-FR-005
kind: FR
module: ORG
feature: org-listing
title: Xem danh sách tổ chức
priority: Must
traces:
  satisfies:
    - ORG-AC-020
    - ORG-AC-021
    - ORG-AC-022
  refines:
    - ORG-UC-005
    - ORG-UC-007
---

# ORG-FR-005 — Xem danh sách tổ chức `[REVIEW]`

- Để làm gì: Quản lý, tìm kiếm Org — cần để chọn Org khi tạo Org con, khoá/mở khoá, hoặc chuyển ngữ cảnh.
- Ai dùng: Đội vận hành (toàn bộ, lọc theo tenant) · Người dùng tenant (Org trong tenant mình + tenant con nếu có quyền)
- Use case: `ORG-UC-005` — Platform. `ORG-UC-007` — Tenant.
- Luật đi kèm: `ORG-BR-002` (mã, tên hiển thị)
