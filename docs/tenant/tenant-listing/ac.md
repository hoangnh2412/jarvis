---
kind: ac
module: TEN
feature: tenant-listing
status: draft
---

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC           | Tên ngắn                                            | FR     | BR             | Loại     | Tag |
| ------------ | --------------------------------------------------- | ------ | -------------- | -------- | --- |
| `TEN-AC-026` | Danh sách hiển thị mã và tên                        | FR-005 | BR-001         | Happy    | `[REVIEW]` |
| `TEN-AC-027` | Chi tiết hiển thị quan hệ cha-con                   | FR-005 | BR-002         | Happy    | `[REVIEW]` |
| `TEN-AC-028` | Quản trị tenant chỉ thấy nhánh mình                 | FR-005 | BR-012         | Happy    | `[REVIEW]` |
| `TEN-AC-029` | Đội vận hành thấy toàn bộ                           | FR-005 | BR-012         | Happy    | `[REVIEW]` |

**Chi tiết — theo FR "Xem danh sách & chi tiết tenant" (xem `fr.md`)**

### TEN-AC-026 — Danh sách hiển thị mã và tên

- FR: `TEN-FR-005` · BR: `TEN-BR-001`

```gherkin
Given có nhiều tenant trong hệ thống
When xem danh sách tenant
Then mỗi dòng hiển thị mã và tên tenant
```

### TEN-AC-027 — Chi tiết hiển thị quan hệ cha-con

- FR: `TEN-FR-005` · BR: `TEN-BR-002`

```gherkin
Given tenant X có cha là A
When xem chi tiết tenant X
Then thấy thông tin cha là A
```

### TEN-AC-028 — Quản trị tenant chỉ thấy nhánh mình

- FR: `TEN-FR-005` · BR: `TEN-BR-012`

```gherkin
Given quản trị tenant A đăng nhập, hệ thống có tenant B (không phải nhánh A)
When xem danh sách tenant
Then chỉ thấy A và các tenant con trong nhánh A
And không thấy B
```

### TEN-AC-029 — Đội vận hành thấy toàn bộ

- FR: `TEN-FR-005` · BR: `TEN-BR-012`

```gherkin
Given đội vận hành đang ở site Platform
When xem danh sách tenant
Then thấy tất cả tenant trong hệ thống
```
