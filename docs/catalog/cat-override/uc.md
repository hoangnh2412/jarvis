---
kind: UC
module: CAT
feature: cat-override
---

# Override và tuỳ chỉnh — Use case

> Luật nghiệp vụ: [BR cat-override](./br.md). Quyết định kiến trúc: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md).

## 1. Danh mục tác nhân

| Actor ID | Tên | Mô tả | Loại |
|----------|-----|-------|------|
| A2 | Tenant admin | Quản trị khách thuê — scope Tenant | Primary |
| A3 | Org admin | Quản trị tổ chức — scope Org | Primary |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace (BR) |
|-------|-----|-------------|----------|------------|
| CAT-UC-005 | Override mục/nhóm từ tầng cao hơn | A2, A3 | Must | BR-008, BR-009 |
| CAT-UC-006 | Ẩn / vô hiệu hoá mục | A2, A3 | Must | BR-010, BR-011, BR-015 |
| CAT-UC-007 | Revert override | A2, A3 | Must | BR-012 |

## 3. Đặc tả use case

### CAT-UC-005 — Override mục/nhóm từ tầng cao hơn

- Actor: Tenant admin (override System), Org admin (override System/Tenant)
- Mục tiêu: Tuỳ chỉnh tên, thứ tự, metadata, hoặc vị trí cây của mục/nhóm từ tầng cao hơn — riêng cho scope của mình
- Điều kiện trước: Mục/nhóm gốc tồn tại ở tầng cao hơn
- Luồng chính:
  1. Admin chọn mục/nhóm từ tầng cao (VD: "Giám đốc" System)
  2. Admin chọn "Tuỳ chỉnh" → nhập tên mới, thứ tự, metadata, vị trí cây (tuỳ chọn)
  3. Hệ thống tạo bản ghi override cùng mã, ở scope admin
  4. Từ giờ admin và người dùng trong scope đó thấy dữ liệu override
  5. Module tiêu thụ vẫn nhận Id bản gốc → không ảnh hưởng tham chiếu
- Luồng lỗi:
  - Override đã tồn tại → cập nhật override
  - Đổi vị trí cây tạo vòng lặp → báo lỗi
- Luật liên quan: `CAT-BR-008`, `CAT-BR-009`, `CAT-BR-016`, `CAT-BR-022`, `CAT-BR-023`
- Ví dụ: Org A override chức vụ "Giám đốc" → đổi tên thành "Giám đốc điều hành". Consumer lưu Id = A02 (System), thấy tên "Giám đốc điều hành".

### CAT-UC-006 — Ẩn / vô hiệu hoá mục

- Actor: Tenant admin, Org admin
- Mục tiêu: Ẩn hoặc vô hiệu hoá mục từ tầng cao hơn — riêng cho scope mình
- Điều kiện trước: Mục gốc tồn tại
- Luồng chính (ẩn):
  1. Admin chọn mục → "Ẩn"
  2. Hệ thống kiểm mục không có con trong cây effective (cấm ẩn mục có con)
  3. Hệ thống kiểm module tiêu thụ không đang sử dụng mục (ICatalogUsageChecker)
  4. Hệ thống tạo override `isHidden = true`
  5. Mục không còn hiển thị trong dropdown cho scope đó
- Luồng chính (vô hiệu hoá):
  1. Admin chọn mục → "Vô hiệu hoá"
  2. Hệ thống kiểm module tiêu thụ
  3. Hệ thống tạo override `isActive = false`
  4. Mục hiển thị nhưng đánh dấu, không cho chọn mới
- Luồng lỗi:
  - Mục có con → "Không thể ẩn — phải ẩn mục con trước"
  - Module tiêu thụ đang dùng → "Không thể vô hiệu hoá — đang được sử dụng"
- Luật liên quan: `CAT-BR-010`, `CAT-BR-011`, `CAT-BR-015`, `CAT-BR-029`

### CAT-UC-007 — Revert override

- Actor: Tenant admin, Org admin
- Mục tiêu: Quay lại mặc định — xoá bản ghi override
- Điều kiện trước: Có override đang tồn tại
- Luồng chính:
  1. Admin chọn mục/nhóm đang override → "Quay lại mặc định"
  2. Hệ thống đánh dấu xoá mềm (DeletedAt) bản ghi override
  3. Từ giờ scope đó thấy dữ liệu từ tầng gốc (System hoặc Tenant)
  4. Module tiêu thụ vẫn nhận Id gốc → không ảnh hưởng
- Luồng lỗi: —
- Luật liên quan: `CAT-BR-012`, `CAT-BR-013`
- Ví dụ: Org A revert override "Giám đốc" → thấy lại tên "Giám đốc" do System đặt. Nếu System đã đổi tên thành "Giám đốc công ty" → Org A thấy "Giám đốc công ty" (BR-017).
