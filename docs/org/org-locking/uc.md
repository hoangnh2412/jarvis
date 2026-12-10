---
kind: UC
module: ORG
feature: org-locking
---

# Use cases — org-locking

## ORG-UC-003 — Khoá tổ chức `[REVIEW]`

- Actor: Đội vận hành (mọi tenant) · Quản trị tenant (chi nhánh con trong nhánh mình)
- Mục tiêu: Ngăn Org tiếp tục ghi dữ liệu (khoá ghi) hoặc ngăn đăng nhập hẳn (khoá hẳn)
- Điều kiện trước: —
- Luồng chính:
  1. Chọn Org, chọn mức khoá (ghi hoặc hẳn)
  2. Hệ thống áp mức khoá; Org con (nếu có) khoá theo
  3. Có hiệu lực từ lần đăng nhập / làm mới phiên kế tiếp
- Luồng lỗi: Quản trị tenant khoá Org ngoài nhánh mình → từ chối
- Luật: `ORG-BR-001`, `ORG-BR-007`
- Minh hoạ: Cửa hàng 1 chậm thanh toán → đội vận hành khoá ghi. Nhân viên cửa hàng đăng nhập lần sau chỉ xem.

## ORG-UC-004 — Mở khoá tổ chức `[REVIEW]`

- Actor: Đội vận hành · Quản trị tenant (nhánh mình)
- Mục tiêu: Org hoạt động lại bình thường
- Điều kiện trước: Org đang ở một trong hai mức khoá
- Luồng chính:
  1. Chọn Org, gỡ mức khoá
  2. Org con (nếu tự nó không khoá riêng) trở về không khoá; có hiệu lực từ lần đăng nhập kế
- Lưu ý: Nếu tenant chứa Org vẫn khoá → mức riêng Org trở về "Không khoá" nhưng mức thật vẫn theo tenant
- Luật: `ORG-BR-001`

## ORG-UC-006 — Quản trị tenant khoá Org trong nhánh mình `[OK]`

> Phần **khoá** của UC-006. Phần tạo → [org-provisioning](../org-provisioning/uc.md). Phần sửa → [org-editing](../org-editing/uc.md).

- Actor: Quản trị tenant (site Tenant, khu quản lý)
- Mục tiêu: Quản trị tenant tự quản lý Org trong nhánh của mình mà không cần đội vận hành
- Điều kiện trước: Tenant của quản trị không đang khoá ghi/hẳn
- Luồng chính: Giống UC-003 nhưng:
  - Tenant chủ = tenant đang đăng nhập (không chọn)
  - Chỉ thao tác được Org trong nhánh tenant mình
- Luật: `ORG-BR-009`, `TEN-BR-010`
- Lưu ý: Code chưa hỗ trợ — doc-debt #6
