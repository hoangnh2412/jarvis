---
kind: FR
module: CAT
feature: cat-management
---

# Quản lý nhóm và mục — Chức năng

> Luật nghiệp vụ: [BR cat-management](./br.md). Use case: [UC cat-management](./uc.md). Tiêu chí chấp nhận: [AC cat-management](./ac.md).

## CAT-FR-001 — Quản lý nhóm danh mục (CRUD)

- Để làm gì: Tạo, sửa nhóm danh mục ở scope System / Tenant / Org. Nhóm phân loại mục danh mục — ví dụ: Chức vụ, Ngạch, Loại đơn vị.
- Ai dùng: Platform admin (System), Tenant admin (Tenant), Org admin (Org)
- Use case: `CAT-UC-002`
- Luật đi kèm: `CAT-BR-002` (nhóm có mã, tên, sortOrder, metadata), `CAT-BR-005` (mọi scope tạo nhóm), `CAT-BR-024` (mã unique theo scope), `CAT-BR-032` (nhóm isSystem không xoá)

## CAT-FR-002 — Quản lý mục danh mục (CRUD)

- Để làm gì: Tạo, sửa mục trong nhóm. Mục là giá trị cụ thể — ví dụ: Kỹ sư, Trưởng phòng, G3 Senior.
- Ai dùng: Platform admin, Tenant admin, Org admin
- Use case: `CAT-UC-003`, `CAT-UC-004`
- Luật đi kèm: `CAT-BR-003` (mục có mã, tên, sortOrder, isActive, isHidden, metadata), `CAT-BR-025` (mã unique theo group+scope), `CAT-BR-026` (mã không đổi)

## CAT-FR-007 — Xoá mục/nhóm

- Để làm gì: Xoá mềm mục hoặc nhóm do mình tạo (không phải isSystem, không phải scope cao hơn). Mục gốc đang được consumer tham chiếu → không xoá.
- Ai dùng: Platform admin, Tenant admin, Org admin
- Use case: `CAT-UC-008`
- Luật đi kèm: `CAT-BR-013` (đã reference → không xoá), `CAT-BR-014` (không xoá scope cao hơn), `CAT-BR-032` (isSystem không xoá)

## CAT-FR-008 — Phân cấp nhóm (inter-group)

- Để làm gì: Cho nhóm thuộc một nhóm cha (1 cấp). Mục trong nhóm con bắt buộc trỏ về mục trong nhóm cha. Ví dụ: nhóm Bậc thuộc nhóm Ngạch — mỗi bậc phải thuộc một ngạch.
- Ai dùng: Platform admin, Tenant admin, Org admin
- Use case: `CAT-UC-009`
- Luật đi kèm: `CAT-BR-019` (inter-group 1 cấp, item bắt buộc trỏ), `CAT-BR-021` (kết hợp)

## CAT-FR-009 — Phân cấp mục (intra-group)

- Để làm gì: Cho mục có mục cha trong cùng nhóm, tạo cây phân cấp không giới hạn. Chống vòng lặp. Override có thể đổi vị trí trong cây. Ví dụ: TGĐ > GĐ > Trưởng phòng > Nhân viên.
- Ai dùng: Platform admin, Tenant admin, Org admin
- Use case: `CAT-UC-009`
- Luật đi kèm: `CAT-BR-020` (intra-group, không giới hạn), `CAT-BR-021` (kết hợp), `CAT-BR-022` (chống vòng lặp), `CAT-BR-023` (override lưu parent)

## CAT-FR-011 — Kiểm tra sử dụng trước vô hiệu hoá/ẩn

- Để làm gì: Trước khi ẩn, vô hiệu hoá, hoặc xoá mục, hệ thống hỏi các module tiêu thụ đã đăng ký (ICatalogUsageChecker). Nếu module đang dùng → chặn.
- Ai dùng: Hệ thống (tự động khi admin thao tác)
- Use case: `CAT-UC-006`, `CAT-UC-008`
- Luật đi kèm: `CAT-BR-029`
