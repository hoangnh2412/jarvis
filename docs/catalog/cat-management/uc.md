---
kind: UC
module: CAT
feature: cat-management
---

# Quản lý nhóm và mục — Use case

> Luật nghiệp vụ: [BR cat-management](./br.md). Quyết định kiến trúc: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md).

## 1. Danh mục tác nhân

| Actor ID | Tên | Mô tả | Loại |
|----------|-----|-------|------|
| A1 | Platform admin | Quản trị nền tảng — scope System | Primary |
| A2 | Tenant admin | Quản trị khách thuê — scope Tenant | Primary |
| A3 | Org admin | Quản trị tổ chức — scope Org | Primary |
| A4 | Consumer module | Module tiêu thụ danh mục (OST, HR…) — in-process | System |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace (BR) |
|-------|-----|-------------|----------|------------|
| CAT-UC-002 | Tạo nhóm danh mục | A1 (A2, A3) | Must | BR-002, BR-005 |
| CAT-UC-003 | Tạo mục danh mục | A1 (A2, A3) | Must | BR-003, BR-005 |
| CAT-UC-004 | Sửa mục danh mục | A1 (A2, A3) | Must | BR-003 |
| CAT-UC-008 | Xoá mục/nhóm | A1 (A2, A3) | Must | BR-013, BR-014 |
| CAT-UC-009 | Quản lý phân cấp cha-con | A1 (A2, A3) | Should | BR-019, BR-020, BR-022, BR-023 |

## 3. Đặc tả use case

### CAT-UC-002 — Tạo nhóm danh mục

- Actor: Platform admin (scope System), Tenant admin (scope Tenant), Org admin (scope Org)
- Mục tiêu: Tạo nhóm danh mục mới ở scope của mình
- Điều kiện trước: —
- Luồng chính:
  1. Admin nhập: mã nhóm, tên, thứ tự, nhóm cha (tuỳ chọn, chỉ 1 cấp), metadata
  2. Hệ thống kiểm mã không trùng trong cùng scope
  3. Hệ thống tạo nhóm
- Luồng lỗi:
  - Mã trùng trong cùng scope → báo lỗi
  - Nhóm cha không tồn tại → báo lỗi
  - Nhóm cha đã có nhóm cha (vượt 1 cấp) → báo lỗi
- Luật liên quan: `CAT-BR-002`, `CAT-BR-005`, `CAT-BR-019`, `CAT-BR-024`

### CAT-UC-003 — Tạo mục danh mục

- Actor: Platform admin, Tenant admin, Org admin
- Mục tiêu: Tạo mục mới trong một nhóm ở scope của mình
- Điều kiện trước: Nhóm đã tồn tại
- Luồng chính:
  1. Admin chọn nhóm, nhập: mã mục, tên, thứ tự, metadata
  2. Nếu nhóm có nhóm cha → bắt buộc chọn mục cha ở nhóm cha (inter-group)
  3. Tuỳ chọn chọn mục cha trong cùng nhóm (intra-group)
  4. Hệ thống kiểm mã không trùng trong cùng (nhóm, scope)
  5. Hệ thống kiểm không tạo vòng lặp cha-con
  6. Hệ thống tạo mục
- Luồng lỗi:
  - Mã trùng → báo lỗi
  - Nhóm có nhóm cha nhưng không chọn mục cha → báo lỗi
  - Vòng lặp cha-con → báo lỗi
- Luật liên quan: `CAT-BR-003`, `CAT-BR-005`, `CAT-BR-019`, `CAT-BR-020`, `CAT-BR-022`, `CAT-BR-025`

### CAT-UC-004 — Sửa mục danh mục

- Actor: Platform admin, Tenant admin, Org admin
- Mục tiêu: Sửa mục do mình tạo (không phải override)
- Điều kiện trước: Mục tồn tại, thuộc scope của mình
- Luồng chính:
  1. Admin chọn mục, sửa: tên, thứ tự, metadata, trạng thái, vị trí cha-con
  2. Mã mục không đổi
  3. Hệ thống kiểm không tạo vòng lặp nếu đổi cha
  4. Hệ thống cập nhật mục
- Luồng lỗi:
  - Cố đổi mã → báo lỗi
  - Vòng lặp cha-con → báo lỗi
  - Mục không thuộc scope mình → báo lỗi
- Luật liên quan: `CAT-BR-003`, `CAT-BR-022`, `CAT-BR-026`

### CAT-UC-008 — Xoá mục/nhóm

- Actor: Platform admin, Tenant admin, Org admin
- Mục tiêu: Xoá mềm mục hoặc nhóm do mình tạo
- Điều kiện trước: Mục/nhóm thuộc scope mình, không phải isSystem
- Luồng chính:
  1. Admin chọn mục/nhóm → "Xoá"
  2. Hệ thống kiểm: (a) không phải isSystem, (b) không phải scope cao hơn, (c) mục gốc không được module tiêu thụ tham chiếu
  3. Hệ thống đánh dấu xoá mềm (DeletedAt)
- Luồng lỗi:
  - Mục isSystem → "Không thể xoá mục hệ thống"
  - Mục thuộc scope cao hơn → "Không thể xoá mục của tầng khác"
  - Mục gốc đang được tham chiếu → "Không thể xoá — đang được sử dụng"
- Luật liên quan: `CAT-BR-013`, `CAT-BR-014`, `CAT-BR-032`

### CAT-UC-009 — Quản lý phân cấp cha-con

- Actor: Platform admin, Tenant admin, Org admin
- Mục tiêu: Sắp xếp mục trong cây phân cấp — đặt mục cha cho mục
- Điều kiện trước: Mục tồn tại, thuộc scope mình (hoặc override)
- Luồng chính (intra-group — cùng nhóm):
  1. Admin chọn mục → đặt mục cha (cùng nhóm)
  2. Hệ thống kiểm không tạo vòng lặp
  3. Hệ thống cập nhật. Ví dụ: Chức vụ "Phó phòng" đặt cha = "Trưởng phòng"
- Luồng chính (inter-group — nhóm cha):
  1. Admin tạo mục trong nhóm con (VD: Bậc) → bắt buộc chọn mục ở nhóm cha (VD: Ngạch)
  2. Hệ thống kiểm mục cha thuộc đúng nhóm cha
  3. Hệ thống lưu liên kết
- Luồng chính (override đổi vị trí):
  1. Admin chọn mục tầng cao → override → đổi vị trí cha
  2. Mục con của mục bị override không tự di chuyển theo
  3. Ví dụ: Override "TP" đổi cha từ GĐ → TGĐ. "Phó phòng" vẫn là con "TP"
- Luồng lỗi:
  - Vòng lặp → "Không thể đặt — tạo vòng lặp"
  - Mục cha không thuộc nhóm cha → báo lỗi
- Luật liên quan: `CAT-BR-019`, `CAT-BR-020`, `CAT-BR-021`, `CAT-BR-022`, `CAT-BR-023`, `CAT-BR-016`
