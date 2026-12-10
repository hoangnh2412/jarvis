---
kind: TC
module: CAT
feature: cat-query
version: "—"
status: Draft
traces:
  tests:
    - CAT-AC-007
    - CAT-AC-008
    - CAT-AC-009
---

# Truy vấn effective — Test Cases

> AC: [ac.md](./ac.md). FR: [fr.md](./fr.md). BR: [br.md](./br.md).

## FR-003 — Truy vấn danh mục effective

### CAT-TC-035 — Gộp 3 tầng scope, tầng gần nhất thắng

- **Trace:** `CAT-AC-007`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có mục "GĐ" tên "Giám đốc". Org A override tên "Giám đốc điều hành".

```gherkin
Given System có mục "GĐ" (Id=A02) tên "Giám đốc" trong nhóm "JOB_POSITION"
And Org A có override mục "GĐ" tên "Giám đốc điều hành"
When truy vấn nhóm "JOB_POSITION" cho Org A
Then kết quả có mục code "GĐ" tên "Giám đốc điều hành"
And Id mục = A02 (Id bản gốc System, không phải Id override)
```

### CAT-TC-036 — Org không override → thấy data System

- **Trace:** `CAT-AC-007` (no override)
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có mục "GĐ" tên "Giám đốc". Org B không override.

```gherkin
Given System có mục "GĐ" (Id=A02) tên "Giám đốc"
And Org B không có override nào cho "GĐ"
When truy vấn nhóm "JOB_POSITION" cho Org B
Then kết quả có mục code "GĐ" tên "Giám đốc", Id=A02
```

### CAT-TC-037 — Mục bị ẩn không có trong kết quả

- **Trace:** `CAT-AC-008`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có mục "PGĐ". Org A override isHidden = true.

```gherkin
Given System có mục "PGĐ" trong nhóm "JOB_POSITION"
And Org A có override mục "PGĐ" với isHidden = true
When truy vấn nhóm "JOB_POSITION" cho Org A
Then kết quả không có mục code "PGĐ"
```

### CAT-TC-038 — Mục ẩn ở Org A vẫn hiện ở Org B

- **Trace:** `CAT-AC-008` (isolation)
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** Org A ẩn "PGĐ", Org B không override.

```gherkin
Given Org A có override ẩn "PGĐ"
And Org B không override "PGĐ"
When truy vấn nhóm "JOB_POSITION" cho Org B
Then kết quả có mục "PGĐ" (Org B không bị ảnh hưởng bởi Org A)
```

### CAT-TC-039 — Tenant con không thấy danh mục tenant cha

- **Trace:** `CAT-AC-009`
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** Tenant "ABC" (cha) có mục "PHO_TONG" ở scope Tenant. "Chi nhánh HN" là tenant con.

```gherkin
Given Tenant "ABC" (cha) có mục "PHO_TONG" ở scope Tenant
And Tenant "Chi nhánh HN" là tenant con của "ABC"
When truy vấn nhóm "JOB_POSITION" cho một Org thuộc "Chi nhánh HN"
Then kết quả không có mục "PHO_TONG"
```

### CAT-TC-040 — Truy vấn mục mới do Org tạo (không phải override) → Id là Id chính nó

- **Trace:** `CAT-AC-007` (non-override item)
- **Layer:** Integration · **Path:** Edge · **Priority:** Should
- **Precondition:** Org A tạo mục "TN" (Trưởng nhóm) riêng, không có ở System.

```gherkin
Given Org A tạo mục mã "TN" tên "Trưởng nhóm" trong nhóm "JOB_POSITION" (không có ở System)
When truy vấn nhóm "JOB_POSITION" cho Org A
Then kết quả có mục "TN" với Id = Id bản ghi Org A (không có bản gốc System)
And truy vấn cho Org B không có mục "TN"
```
