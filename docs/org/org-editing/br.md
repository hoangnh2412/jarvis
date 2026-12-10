---
kind: BR
module: ORG
feature: org-editing
---

# Business Rules — org-editing

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `ORG-BR-010` | **Thông tin cơ bản** của Org: mã, tên, Org cha, tenant chủ, trạng thái khoá. Sửa tên — được. Sửa mã, tenant chủ — không. Đổi Org cha sau khi tạo — `TBD`, để sau. | `[OK]` |

## Việc còn mở

- Mã Org bất biến (phần "Sửa mã — không" của `ORG-BR-010`) đã khớp code (2026-11-30): `OrgManager.UpdateInTenantAsync` chặn đổi `Code`, trả lỗi `OrgErrorCode.CodeImmutable` (98309), nhất quán với Tenant (`TenantErrorCode.CodeImmutable`). Frontend `OrgForm` khoá ô Mã khi sửa (`codeReadOnly`).
