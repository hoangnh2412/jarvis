---
id: "{MOD}-AC-NNN"
kind: AC
module: "{MOD}"
feature: "{feature-slug}"
version: 0.1.0
status: draft
traces:
  satisfies:
    - "{MOD}-FR-NNN"
---

# {MOD}-AC-NNN — {Tên tiêu chí}

> Khung feature theo DOC-07 (`DOC-07-acceptance-criteria.md` trong thư mục templates của minipower). Vai viết: `business-analyst`. Mỗi AC đo được, có Given / When / Then. Test case trỏ về AC từ `tc.md` (vai `quality-control`).

## 1. Mục đích

_(điền — trace tới `fr.md` cùng feature)_

## 2. Danh mục tiêu chí chấp nhận

| AC ID | FR ID | UC ID | Mô tả ngắn | Priority |
|-------|-------|-------|------------|----------|
| {MOD}-AC-NNN | {MOD}-FR-NNN | {MOD}-UC-NNN | | Must |

## 3. Kịch bản Gherkin

```gherkin
Scenario: [Happy path]
  Given [context]
  When [action]
  Then [expected outcome]
```

## 4. Checklist AC (cho non-functional hoặc manual)

_(điền nếu cần)_

## 5. Định nghĩa hoàn thành (DoD) — tham chiếu

_(điền)_

## 6. Truy vết

_(doc-graph sinh chuỗi UC → FR → AC → TC — không chép tay bảng trace)_
