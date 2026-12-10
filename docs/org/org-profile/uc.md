---
kind: UC
module: ORG
feature: org-profile
---

# Use cases — org-profile

## ORG-UC-008 — Xem hồ sơ tổ chức `[REVIEW]`

- Actor: Người dùng Org (site Tenant, khu làm việc Org — đã chọn Org)
- Mục tiêu: Xem thông tin doanh nghiệp của Org đang làm việc
- Điều kiện trước: Đã chọn Org
- Luồng chính:
  1. Mở hồ sơ Org
  2. Xem địa chỉ, điện thoại, email, ngân hàng, người đại diện…
- Luật: `ORG-BR-008`

## ORG-UC-009 — Cập nhật hồ sơ tổ chức `[REVIEW]`

- Actor: Người dùng Org (site Tenant, khu làm việc Org — đã chọn Org)
- Mục tiêu: Điền/sửa thông tin doanh nghiệp để xuất hoá đơn, ký hợp đồng
- Điều kiện trước: Đã chọn Org, Org không bị khoá ghi/hẳn
- Luồng chính:
  1. Mở hồ sơ Org
  2. Sửa thông tin (địa chỉ, ngân hàng, người đại diện…)
  3. Lưu — lần lưu đầu tiên tạo hồ sơ luôn
- Luồng lỗi: Org khoá ghi/hẳn → chỉ xem, không sửa được
- Luật: `ORG-BR-008`, `ORG-BR-001`
- Minh hoạ: Admin Cửa hàng 1 cập nhật địa chỉ, ngân hàng để xuất hoá đơn.
