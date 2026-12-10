---
kind: UC
module: ORG
feature: org-provisioning
---

# Use cases — org-provisioning

## ORG-UC-001 — Tạo tổ chức (Platform) `[REVIEW]`

- Actor: Đội vận hành (site Platform)
- Mục tiêu: Có Org mới trong một tenant, kèm admin để có người vào dựng tiếp
- Điều kiện trước: Tenant đã tồn tại, không bị khoá ghi/hẳn
- Luồng chính:
  1. Đội vận hành chọn tenant chủ
  2. Nhập mã, tên Org
  3. Chọn Org cha (tuỳ chọn, cùng tenant)
  4. Nhập tài khoản quản trị đầu tiên (tên đăng nhập, email, mật khẩu)
  5. Hệ thống tạo Org kèm admin
- Luồng lỗi:
  - Mã trùng trong tenant → từ chối, báo mã đã dùng
  - Tenant khoá ghi/hẳn → từ chối
  - Org cha khoá ghi/hẳn → từ chối
  - Org cha không cùng tenant → từ chối
  - Thiếu admin → từ chối
- Luật: `ORG-BR-002`, `ORG-BR-003`, `ORG-BR-004`, `ORG-BR-005`, `ORG-BR-006`
- Minh hoạ: Đội vận hành tạo "Cửa hàng 1" trong tenant Công ty A, kèm admin. Admin Cửa hàng 1 đăng nhập dựng tiếp.

## ORG-UC-006 — Quản trị tenant tạo Org trong nhánh mình `[OK]`

> Phần **tạo** của UC-006. Phần sửa → [org-editing](../org-editing/uc.md). Phần khoá → [org-locking](../org-locking/uc.md).

- Actor: Quản trị tenant (site Tenant, khu quản lý)
- Mục tiêu: Quản trị tenant tự quản lý Org trong nhánh của mình mà không cần đội vận hành
- Điều kiện trước: Tenant của quản trị không đang khoá ghi/hẳn
- Luồng chính: Giống UC-001 nhưng:
  - Tenant chủ = tenant đang đăng nhập (không chọn)
  - Chỉ thao tác được Org trong nhánh tenant mình
- Luật: `ORG-BR-009`, `TEN-BR-010`
- Lưu ý: Code chưa hỗ trợ — doc-debt #6
