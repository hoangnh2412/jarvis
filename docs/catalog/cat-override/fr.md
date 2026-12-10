---
kind: FR
module: CAT
feature: cat-override
---

# Override và tuỳ chỉnh — Chức năng

> Luật nghiệp vụ: [BR cat-override](./br.md). Use case: [UC cat-override](./uc.md). Tiêu chí chấp nhận: [AC cat-override](./ac.md).

## CAT-FR-004 — Override mục/nhóm từ tầng cao hơn

- Để làm gì: Cho Tenant/Org tuỳ chỉnh tên, thứ tự, metadata, vị trí cây của mục/nhóm System hoặc Tenant — riêng cho scope mình, không ảnh hưởng scope khác. Consumer vẫn nhận Id bản gốc.
- Ai dùng: Tenant admin (override System), Org admin (override System/Tenant)
- Use case: `CAT-UC-005`
- Luật đi kèm: `CAT-BR-008` (override = tạo bản ghi cùng mã), `CAT-BR-009` (Id gốc), `CAT-BR-016` (override ảnh hưởng 1 mục, con không theo), `CAT-BR-017` (override thắng khi tầng gốc đổi), `CAT-BR-018` (nhiều Org override độc lập)

## CAT-FR-005 — Ẩn / vô hiệu hoá mục

- Để làm gì: Ẩn mục không dùng khỏi dropdown (isHidden). Hoặc vô hiệu hoá mục — hiển thị đánh dấu nhưng không cho chọn mới (isActive=false). Phải ẩn từ lá lên (cấm ẩn mục có con).
- Ai dùng: Tenant admin, Org admin
- Use case: `CAT-UC-006`
- Luật đi kèm: `CAT-BR-010` (ẩn), `CAT-BR-011` (vô hiệu hoá), `CAT-BR-015` (cấm ẩn mục có con), `CAT-BR-029` (kiểm consumer trước)

## CAT-FR-006 — Revert override

- Để làm gì: Xoá bản ghi override (đánh dấu DeletedAt) → quay lại dữ liệu mặc định từ tầng gốc. Module tiêu thụ vẫn nhận Id gốc, không ảnh hưởng tham chiếu.
- Ai dùng: Tenant admin, Org admin
- Use case: `CAT-UC-007`
- Luật đi kèm: `CAT-BR-012` (xoá override = revert), `CAT-BR-013` (mục gốc đã reference → không xoá gốc; override xoá được)
