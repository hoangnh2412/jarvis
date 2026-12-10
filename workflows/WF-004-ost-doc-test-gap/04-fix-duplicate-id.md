# WF-004 Bước 04 — Sửa duplicate ID trong ac.md

**Status:** done
**Output:** `docs/org-structure/ost-unit-crud/ac.md`, `docs/org-structure/ost-catalogs/ac.md`

## Kết quả

Docgraph index nhầm heading `## OST-FR-NNN` (dùng để nhóm AC theo FR) thành khai báo FR mới → báo trùng ID. Sửa 5 heading sang dạng `## Tên mục ← OST-FR-NNN` để docgraph không còn parse nhầm:

- `ost-unit-crud/ac.md`: OST-FR-001, 002, 003 (3 heading)
- `ost-catalogs/ac.md`: OST-FR-006, 007 (2 heading)

## Bằng chứng

- 5 chỗ Edit, verify bằng `Grep "^## .+ ← OST-FR-"` — trả đủ 5 dòng khớp
- Trước sửa: `docgraph_check` báo 5 duplicate-id liên quan OST (phát hiện ở bước kiểm tra đầu hội thoại)
