---
kind: AC
module: CAT
feature: cat-query
---

# Truy vấn effective — Acceptance Criteria

> Chức năng: [FR cat-query](./fr.md). Luật: [BR cat-query](./br.md).

## CAT-FR-003 — Truy vấn danh mục effective

### CAT-AC-007 — Gộp 3 tầng scope, tầng gần nhất thắng

- FR: `CAT-FR-003` · BR: `CAT-BR-007`, `CAT-BR-009`

```gherkin
Given System có mục "GĐ" tên "Giám đốc" trong nhóm "JOB_POSITION"
And Org A có override mục "GĐ" tên "Giám đốc điều hành"
When truy vấn nhóm "JOB_POSITION" cho Org A
Then kết quả có mục code "GĐ" tên "Giám đốc điều hành"
And Id mục = Id bản gốc System (không phải Id override)
```

### CAT-AC-008 — Mục bị ẩn không có trong kết quả

- FR: `CAT-FR-003` · BR: `CAT-BR-010`

```gherkin
Given System có mục "PGĐ" trong nhóm "JOB_POSITION"
And Org A có override mục "PGĐ" với isHidden = true
When truy vấn nhóm "JOB_POSITION" cho Org A
Then kết quả không có mục code "PGĐ"
```

### CAT-AC-009 — Tenant con không thấy danh mục tenant cha

- FR: `CAT-FR-003` · BR: `CAT-BR-006`

```gherkin
Given Tenant "ABC" (cha) có mục "PHO_TONG" ở scope Tenant
And Tenant "Chi nhánh HN" là tenant con của "ABC"
When truy vấn nhóm "JOB_POSITION" cho một Org thuộc "Chi nhánh HN"
Then kết quả không có mục "PHO_TONG"
```
