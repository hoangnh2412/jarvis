---
kind: ac
module: TEN
feature: tenant-org-provisioning
status: draft
---

# Acceptance Criteria — tenant-org-provisioning

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
| --- | --- | --- | --- | --- | --- |
| `TEN-AC-010` | Tạo Org thành công | FR-002 | BR-003 | Happy | `[REVIEW]` |
| `TEN-AC-011` | Không tạo Org khi tenant khoá ghi | FR-002 | BR-008 | Negative | `[REVIEW]` |
| `TEN-AC-012` | Không tạo Org khi tenant khoá hẳn | FR-002 | BR-008 | Negative | `[REVIEW]` |
| `TEN-AC-013` | Quản trị tenant tạo Org trong nhánh mình | FR-002 | BR-010 | Happy | `[REVIEW]` |
| `TEN-AC-014` | Quản trị tenant tạo Org ngoài nhánh → từ chối | FR-002 | BR-010 | Negative | `[REVIEW]` |

## TEN-AC-010 — Tạo Org thành công

- FR: `TEN-FR-002` · BR: `TEN-BR-003`

```gherkin
Given tenant A không khoá
When tạo Org "Cửa hàng 1" trong tenant A
Then Org "Cửa hàng 1" được tạo, thuộc tenant A
And Org sở hữu dữ liệu nghiệp vụ riêng (hoá đơn, nhân sự…)
```

## TEN-AC-011 — Không tạo Org khi tenant khoá ghi

- FR: `TEN-FR-002` · BR: `TEN-BR-008`

```gherkin
Given tenant A đang khoá ghi
When tạo Org trong A
Then hệ thống từ chối — không tạo Org dưới tenant đang khoá
```

## TEN-AC-012 — Không tạo Org khi tenant khoá hẳn

- FR: `TEN-FR-002` · BR: `TEN-BR-008`

```gherkin
Given tenant A đang khoá hẳn
When tạo Org trong A
Then hệ thống từ chối — không tạo Org dưới tenant đang khoá
```

## TEN-AC-013 — Quản trị tenant tạo Org trong nhánh mình

- FR: `TEN-FR-002` · BR: `TEN-BR-010`

```gherkin
Given quản trị tenant A đăng nhập, chi nhánh X thuộc nhánh A, X không khoá
When tạo Org trong X
Then Org được tạo thành công trong X
```

## TEN-AC-014 — Quản trị tenant tạo Org ngoài nhánh → từ chối

- FR: `TEN-FR-002` · BR: `TEN-BR-010`

```gherkin
Given quản trị tenant A đăng nhập, tenant B không thuộc nhánh A
When cố tạo Org trong B
Then hệ thống từ chối — chỉ tạo được trong nhánh mình
```
