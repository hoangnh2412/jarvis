---
kind: UC
module: ORG
feature: org-editing
---

# Use cases — org-editing

## ORG-UC-002 — Sửa thông tin tổ chức `[REVIEW]`

- Actor: Đội vận hành (site Platform) · Quản trị tenant (site Tenant, khu quản lý — trong nhánh mình)
- Mục tiêu: Cập nhật tên Org khi thay đổi
- Điều kiện trước: Org đã tồn tại
- Luồng chính:
  1. Chọn Org
  2. Sửa tên
  3. Lưu
- Luồng lỗi: Mã không được sửa → hệ thống không cho đổi mã
- Luật: `ORG-BR-010`
- Minh hoạ: Đổi tên "Cửa hàng 1" thành "Cửa hàng Hoàn Kiếm".

## ORG-UC-006 — Quản trị tenant sửa Org trong nhánh mình `[OK]`

> Phần **sửa** của UC-006. Phần tạo → [org-provisioning](../org-provisioning/uc.md). Phần khoá → [org-locking](../org-locking/uc.md).

- Actor: Quản trị tenant (site Tenant, khu quản lý)
- Mục tiêu: Quản trị tenant tự quản lý Org trong nhánh của mình mà không cần đội vận hành
- Điều kiện trước: Tenant của quản trị không đang khoá ghi/hẳn
- Luồng chính: Giống UC-002 nhưng:
  - Tenant chủ = tenant đang đăng nhập (không chọn)
  - Chỉ thao tác được Org trong nhánh tenant mình
- Luật: `ORG-BR-009`, `TEN-BR-010`
- Lưu ý: Code chưa hỗ trợ — doc-debt #6
