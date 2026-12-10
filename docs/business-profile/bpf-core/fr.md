---
kind: FR
module: BPF
feature: bpf-core
---

# Functional Requirements — bpf-core

| ID | Tên | Để làm gì | UC | BR | Priority | Tag |
|---|---|---|---|---|---|---|
| `BPF-FR-001` | Xem hồ sơ doanh nghiệp | Xem thông tin doanh nghiệp của đơn vị đang làm việc (18 trường lõi + extension) | UC-001 | BR-001 | Must | `[REVIEW]` |
| `BPF-FR-002` | Cập nhật hồ sơ doanh nghiệp | Điền/sửa thông tin; lần lưu đầu tạo hồ sơ luôn (Org/Tenant 1:1); MST bắt buộc; MST duy nhất trong Org; khoá → chỉ xem; phải có quyền | UC-002 | BR-001, BR-002, BR-006 | Must | `[REVIEW]` |
| `BPF-FR-003` | Tạo hồ sơ doanh nghiệp (pháp nhân) | Tạo hồ sơ mới trong Org để gắn vào đơn vị; MST bắt buộc, duy nhất trong Org; phải có quyền | UC-003 | BR-001, BR-003, BR-006 | Must | `[REVIEW]` |

## Chi tiết

### BPF-FR-001 — Xem hồ sơ doanh nghiệp

- **Ai dùng:** Người dùng có quyền xem hồ sơ
- **Use case:** `BPF-UC-001`
- **Luật:** `BPF-BR-001` (18 trường lõi + extension, 1:1 + thừa kế)
- Hiển thị đầy đủ 18 trường lõi và khối mở rộng (nếu có)
- Hồ sơ chưa có → hiển thị trang rỗng, không báo lỗi
- Đơn vị không gắn hồ sơ riêng → hiển thị hồ sơ thừa kế từ đơn vị cha gần nhất

### BPF-FR-002 — Cập nhật hồ sơ doanh nghiệp

- **Ai dùng:** Người dùng có quyền sửa hồ sơ doanh nghiệp
- **Use case:** `BPF-UC-002`
- **Luật:** `BPF-BR-001` (upsert, 18 trường), `BPF-BR-002` (khoá → chỉ xem), `BPF-BR-006` (MST unique)
- Phải có quyền sửa hồ sơ — không có quyền → báo lỗi
- Lần lưu đầu tiên tạo hồ sơ luôn (Org/Tenant 1:1)
- MST bắt buộc — không lưu được nếu trống
- MST duy nhất trong Org — trùng → báo lỗi
- Validate giới hạn ký tự theo bảng trường (`BPF-BR-001`)
- Đơn vị khoá ghi/hẳn → không sửa được

### BPF-FR-003 — Tạo hồ sơ doanh nghiệp (pháp nhân)

- **Ai dùng:** Người quản lý cơ cấu tổ chức
- **Use case:** `BPF-UC-003`
- **Luật:** `BPF-BR-001` (entity BPF), `BPF-BR-003` (gắn OrgUnit 1:1), `BPF-BR-006` (MST unique)
- Phải có quyền quản lý hồ sơ — không có quyền → báo lỗi
- Tạo hồ sơ mới trong Org — MST bắt buộc, duy nhất trong Org
- Hồ sơ tạo xong sẵn sàng gắn vào đơn vị (OrgUnit.businessProfileId, 1:1)
