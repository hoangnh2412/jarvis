---
id: TEN-UC-003
kind: uc
module: TEN
feature: tenant-org-provisioning
status: draft
traces:
  implements:
    - TEN-FR-002
---

# TEN-UC-003 — Tự mở Org trong nhánh mình `[REVIEW]`

- Actor: Quản trị tenant (ở tenant A hoặc một chi nhánh của A)
- Mục tiêu: Có nơi lưu dữ liệu nghiệp vụ riêng (hoá đơn, nhân sự…) cho tenant/chi nhánh của mình
- Điều kiện trước: Tenant đang thao tác không đang khoá ghi / khoá hẳn
- Luồng chính:
  1. Quản trị nhập tên Org
  2. Hệ thống tạo Org thuộc đúng tenant đang thao tác
- Luồng lỗi: Tenant đang khoá ghi hoặc khoá hẳn → từ chối tạo
- Luật liên quan: `TEN-BR-003`, `TEN-BR-008`, `TEN-BR-010`
