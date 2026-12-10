---
kind: UC
module: ORG
feature: org-listing
---

# Use cases — org-listing

## ORG-UC-005 — Xem danh sách tổ chức (Platform) `[REVIEW]`

- Actor: Đội vận hành (site Platform)
- Mục tiêu: Quản lý, tìm kiếm Org trên toàn bộ hệ thống
- Luồng chính:
  1. Mở danh sách Org
  2. Thấy Org của mọi tenant
  3. Lọc theo tenant, mức khoá, tìm kiếm theo mã/tên
- Luật: `ORG-BR-002`

## ORG-UC-007 — Xem danh sách tổ chức (Tenant) `[OK]`

- Actor: Người dùng tenant (site Tenant)
- Mục tiêu: Xem Org trong phạm vi tenant của mình
- Luồng chính:
  1. Mở danh sách Org
  2. Thấy Org của tenant mình và tenant con (nếu có quyền chuyển tenant — xem IAM)
  3. Chỉ đọc — không tạo/sửa/khoá ở đây (việc quản lý là UC-006)

## Việc còn mở

- UC-007 (danh sách Tenant): phạm vi Org từ tenant con phụ thuộc quyền ở IAM (`DEC-REQ-005`), code chưa kiểm quyền (doc-debt #10).
