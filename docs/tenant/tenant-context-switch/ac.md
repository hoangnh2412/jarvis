---
kind: ac
module: TEN
feature: tenant-context-switch
status: draft
---

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
| --- | --- | --- | --- | --- | --- |
| `TEN-AC-030` | Thiếu quyền "chuyển tenant" dù tenant đích thuộc nhánh → từ chối | FR-004 | BR-009 | Negative | `[OK]` |

## `TEN-AC-030` — Thiếu quyền "chuyển tenant" dù tenant đích thuộc nhánh → từ chối

- FR: `TEN-FR-004` · BR: `TEN-BR-009`

```gherkin
Given quản trị tenant A đăng nhập (JWT tenant = A), tenant B là tenant con thuộc nhánh A
And tài khoản A không có quyền "chuyển tenant"
When gửi request (vd tạo Org) kèm header X-Tenant-Id = B
Then hệ thống từ chối — B thuộc nhánh nhưng thiếu quyền "chuyển tenant" nên không được vào
```

## Việc còn mở

- Luật chi tiết (hai quyền "chuyển tenant" / "chuyển org") thuộc module IAM, chưa có DOC-04 — nội dung đầy đủ viết ở đó khi tới lượt (doc-debt #8).
- Code hiện tự động cho vào theo cây, **chưa kiểm quyền này** — `TEN-AC-030` mô tả đúng luật đã chốt nghiệp vụ nhưng chưa pass nếu chạy ngay bây giờ (doc-debt #10).
