# WF-004 Bước 01 — Thiết kế SAD module OrgStructure

**Status:** done
**Output:** `docs/org-structure/sad.md`

## Kết quả

- 8 mục theo khuôn `_template/feature/sad.md`: giới thiệu, mục tiêu/ràng buộc, stakeholder, 4 góc nhìn kiến trúc (package, component, ERD, index, API endpoints, dependency graph, DI registration), mối quan tâm xuyên suốt, quyết định kiến trúc, rủi ro/nợ kỹ thuật
- ERD cover 7 entity: OrganizationalUnit, LegalEntity, JobTitle, Position, OrgUnitType, OrgUnitMember, LegalEntityProfile + catalog phụ (JobGrade, JobPosition)
- API section liệt kê 31 endpoint dưới `api/v1/org-structure`
- Trace 9 FR active (OST-FR-001…004, 006, 007, 009, 010, 011)
- 6 rủi ro/nợ kỹ thuật (R1…R6), trỏ đúng gap unit test + autotest

## Bằng chứng

- File: `docs/org-structure/sad.md` — 8 mục, status Draft
- Nguồn: `codegraph_explore` 5 lần đọc `OrgStructureManager`, `OrgStructureStore`, `OrgUnitPathFilter`, DI extensions, templates; đọc `fr.md` của 6 feature + ADR `2026-10-17_platform_orgstructure-module.md`
- Review: anh hoangnh không yêu cầu sửa khi trình bày kết quả bước này trong chat 2026-12-02
