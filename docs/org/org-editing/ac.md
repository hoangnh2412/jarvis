---
kind: AC
module: ORG
feature: org-editing
---

# Acceptance Criteria — org-editing

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `ORG-AC-011` | Sửa tên thành công | FR-002 | BR-010 | Happy | `[REVIEW]` |
| `ORG-AC-029` | Quản trị tenant sửa tên Org trong nhánh mình | FR-002 | BR-010, BR-009 | Happy | `[OK]` |
| `ORG-AC-030` | Quản trị tenant sửa Org ngoài nhánh → từ chối | FR-002 | BR-009 | Negative | `[OK]` |

## ORG-AC-011 — Sửa tên thành công

- FR: `ORG-FR-002` · BR: `ORG-BR-010`

```gherkin
Given Org "Cửa hàng 1" đang hoạt động
When sửa tên thành "Cửa hàng Hoàn Kiếm"
Then tên được cập nhật thành "Cửa hàng Hoàn Kiếm"
```

## ORG-AC-029 — Quản trị tenant sửa tên Org trong nhánh mình

- FR: `ORG-FR-002` · BR: `ORG-BR-010`, `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập, Org "Cửa hàng 1" thuộc tenant A
When sửa tên Org "Cửa hàng 1" thành "Cửa hàng Hoàn Kiếm"
Then tên được cập nhật thành công
```

## ORG-AC-030 — Quản trị tenant sửa Org ngoài nhánh → từ chối

- FR: `ORG-FR-002` · BR: `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập, Org "Kho" thuộc tenant B (ngoài nhánh A)
When cố sửa tên Org "Kho"
Then hệ thống từ chối — Org ngoài nhánh tenant đang làm việc
```

### Việc còn mở

- Code site Tenant (`AppOrgController`) hiện chưa có Update — doc-debt #6.
