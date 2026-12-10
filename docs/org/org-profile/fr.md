---
id: ORG-FR-006
kind: FR
module: ORG
feature: org-profile
title: Xem / cập nhật hồ sơ tổ chức
priority: Must
traces:
  refines: [ORG-UC-008, ORG-UC-009]
---

# Functional Requirements — org-profile

## ORG-FR-006 — Xem hồ sơ tổ chức `[REVIEW]`

- Để làm gì: Xem thông tin doanh nghiệp của Org đang làm việc (địa chỉ, ngân hàng, người đại diện).
- Ai dùng: Người dùng Org (site Tenant, khu làm việc Org)
- Use case: `ORG-UC-008`
- Luật đi kèm: `ORG-BR-008` (một Org một hồ sơ; phần lõi + khối mở rộng)

## ORG-FR-007 — Cập nhật hồ sơ tổ chức `[REVIEW]`

- Để làm gì: Điền/sửa thông tin doanh nghiệp để xuất hoá đơn, ký hợp đồng. Lần lưu đầu tiên tạo hồ sơ luôn.
- Ai dùng: Người dùng Org (site Tenant, khu làm việc Org)
- Use case: `ORG-UC-009`
- Luật đi kèm: `ORG-BR-008` (xem và sửa, không tạo riêng), `ORG-BR-001` (Org khoá ghi/hẳn → chỉ xem)
