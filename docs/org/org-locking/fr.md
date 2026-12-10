---
id: ORG-FR-003
kind: FR
module: ORG
feature: org-locking
title: Khoá / mở khoá tổ chức
priority: Must
traces:
  refines: [ORG-UC-003, ORG-UC-004, ORG-UC-006]
---

# Functional Requirements — org-locking

## ORG-FR-003 — Khoá tổ chức `[REVIEW]`

- Để làm gì: Chuyển Org sang trạng thái khoá ghi (chỉ xem) hoặc khoá hẳn (không đăng nhập được) — ví dụ khi Org chậm thanh toán, nghỉ kinh doanh.
- Ai dùng: Đội vận hành (mọi tenant) · Quản trị tenant (nhánh mình)
- Use case: `ORG-UC-003`, `ORG-UC-006`
- Luật đi kèm: `ORG-BR-001` (2 mức, lan xuống con, mức thật = max chuỗi), `ORG-BR-007` (hiệu lực từ lần đăng nhập kế)

## ORG-FR-004 — Mở khoá tổ chức `[REVIEW]`

- Để làm gì: Khôi phục hoạt động Org sau khi đã xử lý lý do bị khoá.
- Ai dùng: Đội vận hành · Quản trị tenant (nhánh mình)
- Use case: `ORG-UC-004`, `ORG-UC-006`
- Luật đi kèm: `ORG-BR-001` (mức riêng Org trở về "Không khoá"; nếu tenant vẫn khoá, mức thật vẫn theo tenant)

## Việc còn mở

- `ORG-FR-003` phần quản trị tenant tự khoá: code chưa hỗ trợ (doc-debt #6).
