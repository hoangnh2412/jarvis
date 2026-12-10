---
kind: TC
module: CAT
feature: cat-seed
version: "—"
status: Draft
traces:
  tests:
    - CAT-AC-029
---

# Dữ liệu mặc định — Test Cases

> AC: [ac.md](./ac.md). FR: [fr.md](./fr.md). BR: [br.md](./br.md).

## FR-010 — Seed mặc định

### CAT-TC-041 — Seed 5 nhóm System khi deploy

- **Trace:** `CAT-AC-029`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Hệ thống vừa cài đặt lần đầu (EF migration đã chạy).

```gherkin
Given hệ thống vừa cài đặt lần đầu
When truy vấn nhóm danh mục
Then có 5 nhóm mặc định: JOB_TITLE, JOB_POSITION, JOB_GRADE, JOB_STEP, UNIT_TYPE
And mỗi nhóm có isSystem = true
```

### CAT-TC-042 — Nhóm seed có mục mặc định

- **Trace:** `CAT-AC-029`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Hệ thống vừa cài đặt lần đầu.

```gherkin
Given hệ thống vừa cài đặt lần đầu
When truy vấn mục trong nhóm "JOB_POSITION"
Then có các mục mặc định (TGĐ, GĐ, TP, NV…)
And mỗi mục có isSystem = true
And mục có cây cha-con đúng (TGĐ → GĐ → TP)
```

### CAT-TC-043 — Nhóm JOB_STEP trỏ nhóm cha JOB_GRADE

- **Trace:** `CAT-AC-029`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Hệ thống vừa cài đặt lần đầu.

```gherkin
Given hệ thống vừa cài đặt lần đầu
When truy vấn nhóm "JOB_STEP"
Then nhóm có parentGroupCode = "JOB_GRADE"
And mỗi mục bậc (B1, B2…) có parentItemId trỏ mục ngạch tương ứng
```

### CAT-TC-044 — Deploy version mới thêm mục seed → additive

- **Trace:** `CAT-AC-029` (additive migration)
- **Layer:** Integration · **Path:** Edge · **Priority:** Should
- **Precondition:** Hệ thống đã cài trước đó, có dữ liệu.

```gherkin
Given hệ thống đã cài và có dữ liệu danh mục
When deploy version mới có migration thêm mục "CTO" vào nhóm "JOB_POSITION"
Then mục "CTO" xuất hiện trong nhóm "JOB_POSITION" ở scope System
And các mục cũ không bị ảnh hưởng
```
