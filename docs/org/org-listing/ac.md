---
kind: AC
module: ORG
feature: org-listing
---

# Acceptance Criteria — org-listing

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `ORG-AC-020` | Danh sách Platform lọc theo tenant | FR-005 | BR-002 | Happy | `[REVIEW]` |
| `ORG-AC-021` | Danh sách Platform — đội vận hành thấy mọi tenant | FR-005 | BR-002 | Happy | `[REVIEW]` |
| `ORG-AC-022` | Danh sách Tenant — thấy Org trong phạm vi | FR-005 | — | Happy | `[REVIEW]` |

## ORG-AC-020 — Danh sách Platform lọc theo tenant

- FR: `ORG-FR-005` · BR: `ORG-BR-002`

```gherkin
Given 2 tenant (A, B), mỗi tenant có 2 Org
When đội vận hành lọc danh sách theo tenant A
Then chỉ hiện Org của tenant A
```

## ORG-AC-021 — Danh sách Platform — đội vận hành thấy mọi tenant

- FR: `ORG-FR-005` · BR: `ORG-BR-002`

```gherkin
Given đội vận hành đang ở site Platform
When xem danh sách Org không lọc
Then thấy Org của tất cả tenant
```

## ORG-AC-022 — Danh sách Tenant — thấy Org trong phạm vi

- FR: `ORG-FR-005`

```gherkin
Given người dùng tenant A, A có 2 Org, tenant con X có 1 Org
When xem danh sách Org ở site Tenant
Then thấy Org của A
And thấy Org của X nếu có quyền chuyển tenant (IAM)
```
