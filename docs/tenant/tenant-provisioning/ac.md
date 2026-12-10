---
kind: ac
module: TEN
feature: tenant-provisioning
status: draft
---

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
| --- | --- | --- | --- | --- | --- |
| `TEN-AC-001` | Tạo tenant gốc kèm admin | FR-001 | BR-001, BR-004 | Happy | `[REVIEW]` |
| `TEN-AC-002` | Mã trùng → từ chối | FR-001 | BR-001 | Negative | `[REVIEW]` |
| `TEN-AC-003` | Mã không đổi sau khi tạo | FR-001 | BR-001 | Negative | `[REVIEW]` |
| `TEN-AC-004` | Tạo tenant con, cha hợp lệ | FR-001 | BR-002, BR-004 | Happy | `[REVIEW]` |
| `TEN-AC-005` | Cha tạo vòng → từ chối | FR-001 | BR-002 | Negative | `[REVIEW]` |
| `TEN-AC-006` | Không tạo khi cha khoá ghi | FR-001 | BR-008 | Negative | `[REVIEW]` |
| `TEN-AC-007` | Không tạo khi cha khoá hẳn | FR-001 | BR-008 | Negative | `[REVIEW]` |
| `TEN-AC-008` | Quản trị tenant tự tạo chi nhánh trong nhánh mình | FR-001 | BR-010 | Happy | `[REVIEW]` |
| `TEN-AC-009` | Quản trị tenant tạo ngoài nhánh → từ chối | FR-001 | BR-010 | Negative | `[REVIEW]` |

**Chi tiết — theo FR "Tạo tenant" (xem `fr.md`)**

### TEN-AC-001 — Tạo tenant gốc kèm admin

- FR: `TEN-FR-001` · BR: `TEN-BR-001`, `TEN-BR-004`

```
Given đội vận hành đang ở site Platform
When tạo tenant mới với mã "ABC" và tên "Doanh nghiệp ABC"
Then hệ thống tạo tenant "ABC" thành công
And tenant có một tài khoản quản trị đầu tiên sẵn sàng đăng nhập
```

### TEN-AC-002 — Mã trùng → từ chối

- FR: `TEN-FR-001` · BR: `TEN-BR-001`

```gherkin
Given đã có tenant mã "ABC" trong hệ thống
When tạo tenant mới với mã "ABC"
Then hệ thống từ chối, báo mã đã tồn tại
```

### TEN-AC-003 — Mã không đổi sau khi tạo

- FR: `TEN-FR-001` · BR: `TEN-BR-001`

```gherkin
Given tenant mã "ABC" đã tồn tại
When cố đổi mã tenant thành "XYZ"
Then hệ thống từ chối — mã không đổi được sau khi tạo
```

### TEN-AC-004 — Tạo tenant con, cha hợp lệ

- FR: `TEN-FR-001` · BR: `TEN-BR-002`, `TEN-BR-004`

```gherkin
Given tenant A đã tồn tại, không khoá
When tạo tenant X với cha = A
Then hệ thống tạo tenant X thành công, cha là A
And tenant X có tài khoản quản trị đầu tiên
```

### TEN-AC-005 — Cha tạo vòng → từ chối

- FR: `TEN-FR-001` · BR: `TEN-BR-002`

```gherkin
Given cây tenant: A → X → Y (A gốc, X con A, Y con X)
When cố đặt cha của A = Y
Then hệ thống từ chối — tạo vòng trong cây tenant
```

### TEN-AC-006 — Không tạo khi cha khoá ghi

- FR: `TEN-FR-001` · BR: `TEN-BR-008`

```gherkin
Given tenant A đang khoá ghi
When tạo tenant con dưới A
Then hệ thống từ chối — không tạo tenant dưới tenant đang khoá
```

### TEN-AC-007 — Không tạo khi cha khoá hẳn

- FR: `TEN-FR-001` · BR: `TEN-BR-008`

```gherkin
Given tenant A đang khoá hẳn
When tạo tenant con dưới A
Then hệ thống từ chối — không tạo tenant dưới tenant đang khoá
```

### TEN-AC-008 — Quản trị tenant tự tạo chi nhánh trong nhánh mình

- FR: `TEN-FR-001` · BR: `TEN-BR-010`

```gherkin
Given quản trị tenant A đăng nhập, tenant A không khoá
When tạo tenant con X trong nhánh A
Then hệ thống tạo X thành công, cha là A, kèm admin đầu tiên
```

### TEN-AC-009 — Quản trị tenant tạo ngoài nhánh → từ chối

- FR: `TEN-FR-001` · BR: `TEN-BR-010`

```gherkin
Given quản trị tenant A đăng nhập, tenant B không thuộc nhánh A
When cố tạo tenant con dưới B
Then hệ thống từ chối — chỉ tạo được trong nhánh mình
```
