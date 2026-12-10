---
kind: AC
module: CAT
feature: cat-seed
---

# Dữ liệu mặc định — Acceptance Criteria

> Chức năng: [FR cat-seed](./fr.md). Luật: [BR cat-seed](./br.md).

## CAT-FR-010 — Seed mặc định

### CAT-AC-029 — Seed System khi deploy

- FR: `CAT-FR-010` · BR: `CAT-BR-032`, `CAT-BR-033`

```gherkin
Given hệ thống vừa cài đặt lần đầu
When truy vấn nhóm danh mục
Then có 5 nhóm mặc định: JOB_TITLE, JOB_POSITION, JOB_GRADE, JOB_STEP, UNIT_TYPE
And mỗi nhóm có isSystem = true
And mỗi nhóm có mục seed mặc định
```
