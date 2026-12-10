---
kind: AC
module: ORG
feature: org-provisioning
---

# Acceptance Criteria — org-provisioning

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `ORG-AC-001` | Tạo Org thành công kèm admin | FR-001 | BR-002, BR-004 | Happy | `[REVIEW]` |
| `ORG-AC-002` | Mã trùng trong tenant → từ chối | FR-001 | BR-002 | Negative | `[REVIEW]` |
| `ORG-AC-003` | Mã không đổi sau khi tạo | FR-001 | BR-002 | Negative | `[REVIEW]` |
| `ORG-AC-004` | Tạo Org con, cha hợp lệ cùng tenant | FR-001 | BR-003 | Happy | `[REVIEW]` |
| `ORG-AC-005` | Cha tạo vòng → từ chối | FR-001 | BR-003 | Negative | `[REVIEW]` |
| `ORG-AC-006` | Cha không cùng tenant → từ chối | FR-001 | BR-003 | Negative | `[REVIEW]` |
| `ORG-AC-007` | Thiếu admin → từ chối | FR-001 | BR-004 | Negative | `[REVIEW]` |
| `ORG-AC-008` | Tenant khoá ghi → không tạo Org | FR-001 | BR-005 | Negative | `[REVIEW]` |
| `ORG-AC-009` | Tenant khoá hẳn → không tạo Org | FR-001 | BR-005 | Negative | `[REVIEW]` |
| `ORG-AC-010` | Org cha khoá ghi → không tạo Org con | FR-001 | BR-006 | Negative | `[REVIEW]` |
| `ORG-AC-026` | Quản trị tenant tạo Org trong tenant đang làm việc | FR-001 | BR-009, TEN-BR-010 | Happy | `[OK]` |
| `ORG-AC-027` | Quản trị tenant gửi tenant ngoài nhánh → từ chối | FR-001 | BR-009 | Negative | `[OK]` |
| `ORG-AC-028` | Quản trị tenant tạo Org con, cha ngoài nhánh → từ chối | FR-001 | BR-009, BR-003 | Negative | `[OK]` |
| `ORG-AC-034` | Quản trị tenant chuyển sang tenant con rồi tạo Org trong đó | FR-001 | BR-009 (liên quan TEN-BR-009) | Happy | `[OK]` |

## ORG-AC-001 — Tạo Org thành công kèm admin

- FR: `ORG-FR-001` · BR: `ORG-BR-002`, `ORG-BR-004`

```gherkin
Given tenant A đang hoạt động (không khoá)
When đội vận hành nhập mã "CH01", tên "Cửa hàng 1", chọn tenant A, nhập admin
Then hệ thống tạo Org "CH01" thành công trong tenant A
And Org có tài khoản quản trị đầu tiên sẵn sàng đăng nhập
```

## ORG-AC-002 — Mã trùng trong tenant → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-002`

```gherkin
Given tenant A đã có Org mã "CH01"
When tạo Org mã "CH01" trong tenant A
Then hệ thống từ chối, báo mã đã tồn tại
```

## ORG-AC-003 — Mã không đổi sau khi tạo

- FR: `ORG-FR-001` · BR: `ORG-BR-002`

```gherkin
Given Org mã "CH01" đã tồn tại
When cố đổi mã thành "CH99"
Then hệ thống từ chối — mã không đổi được sau khi tạo
```

## ORG-AC-004 — Tạo Org con, cha hợp lệ cùng tenant

- FR: `ORG-FR-001` · BR: `ORG-BR-003`

```gherkin
Given tenant A có Org "Trụ sở" đang hoạt động
When tạo Org "Chi nhánh 1" với cha = "Trụ sở" trong tenant A
Then Org "Chi nhánh 1" được tạo, cha là "Trụ sở"
```

## ORG-AC-005 — Cha tạo vòng → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-003`

```gherkin
Given cây Org trong tenant A: Trụ sở → Chi nhánh 1 → Cửa hàng X
When cố đặt cha của Trụ sở = Cửa hàng X
Then hệ thống từ chối — tạo vòng trong cây Org
```

## ORG-AC-006 — Cha không cùng tenant → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-003`

```gherkin
Given Org "Kho" thuộc tenant B
When tạo Org mới trong tenant A với cha = "Kho" (tenant B)
Then hệ thống từ chối — Org cha phải cùng tenant
```

## ORG-AC-007 — Thiếu admin → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-004`

```gherkin
Given tenant A đang hoạt động
When tạo Org mà không nhập tài khoản quản trị đầu tiên
Then hệ thống từ chối — tạo Org bắt buộc kèm admin
```

## ORG-AC-008 — Tenant khoá ghi → không tạo Org

- FR: `ORG-FR-001` · BR: `ORG-BR-005`

```gherkin
Given tenant A đang khoá ghi
When tạo Org trong tenant A
Then hệ thống từ chối — không tạo Org dưới tenant đang khoá
```

## ORG-AC-009 — Tenant khoá hẳn → không tạo Org

- FR: `ORG-FR-001` · BR: `ORG-BR-005`

```gherkin
Given tenant A đang khoá hẳn
When tạo Org trong tenant A
Then hệ thống từ chối — không tạo Org dưới tenant đang khoá
```

## ORG-AC-010 — Org cha khoá ghi → không tạo Org con

- FR: `ORG-FR-001` · BR: `ORG-BR-006`

```gherkin
Given Org "Trụ sở" trong tenant A đang khoá ghi
When tạo Org con dưới "Trụ sở"
Then hệ thống từ chối — không tạo Org dưới Org cha đang khoá
```

## ORG-AC-026 — Quản trị tenant tạo Org trong tenant đang làm việc

- FR: `ORG-FR-001` · BR: `ORG-BR-009`, `TEN-BR-010`

```gherkin
Given quản trị tenant A đăng nhập (JWT tenant = A), không gửi X-Tenant-Id hoặc gửi đúng A
When tạo Org "Cửa hàng 1" kèm admin
Then hệ thống tạo Org thành công, tenant chủ = A
```

## ORG-AC-027 — Quản trị tenant gửi tenant ngoài nhánh → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập (JWT tenant = A), tenant B không thuộc nhánh (cây) của A
When gửi request tạo Org kèm header X-Tenant-Id = B
Then hệ thống từ chối — ngoài phạm vi (403, tương đương ScopeErrorCode.OutOfScope)
```

## ORG-AC-028 — Quản trị tenant tạo Org con, cha ngoài nhánh → từ chối

- FR: `ORG-FR-001` · BR: `ORG-BR-009`, `ORG-BR-003`

```gherkin
Given quản trị tenant A đăng nhập, Org "Kho" thuộc tenant B (ngoài nhánh A)
When cố tạo Org con trong nhánh A với cha = "Kho"
Then hệ thống từ chối — Org cha phải nằm trong nhánh tenant đang làm việc
```

## ORG-AC-034 — Quản trị tenant chuyển sang tenant con rồi tạo Org trong đó

- FR: `ORG-FR-001` · BR: `ORG-BR-009` · liên quan: `TEN-BR-009` (quyền "chuyển tenant")

```gherkin
Given quản trị tenant A đăng nhập, tenant B là tenant con thuộc nhánh A, tài khoản A có quyền "chuyển tenant"
When gửi request tạo Org kèm header X-Tenant-Id = B
Then hệ thống cho tạo Org, tenant chủ = B
```

### Việc còn mở

- `ORG-AC-027`, `ORG-AC-034`: mô tả đúng luật đã chốt nghiệp vụ, nhưng code hiện **chưa kiểm quyền "chuyển tenant"** (chỉ kiểm thuộc cây hay không) — xem `TEN-BR-009`, doc-debt #10. Trường hợp thiếu quyền dù thuộc nhánh: `TEN-AC-030` (`docs/tenant/tenant-context-switch/ac.md`).
- Code site Tenant (`AppOrgController`) hiện chưa có Create/Update/SetLock — doc-debt #6.
