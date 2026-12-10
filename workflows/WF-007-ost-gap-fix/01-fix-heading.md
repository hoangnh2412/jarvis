# WF-007 Bước 01 — Fix heading duplicate ID docgraph

**Status:** done
**Output:** `docs/org-structure/ost-unit-crud/ac.md`, `docs/org-structure/ost-catalogs/ac.md`

## Kết quả

Bỏ hẳn pattern `OST-FR-NNN` khỏi heading `##` trong ac.md (backtick vẫn bị parse):
- `## Tạo đơn vị (ref \`OST-FR-001\`)` → `## Tạo đơn vị`
- Tương tự cho FR-002, FR-003, FR-006, FR-007
- FR ref giữ nguyên ở dòng `- FR:` trong mỗi AC block

## Bằng chứng

- `docgraph_check` sau sửa: **0 OST FAIL** (trước: 5 duplicate-id)
- 4 WARN còn lại đều deprecated (FR-005 no-ac, AC-027/028/029 no-test) — đúng, không cần sửa
