# WF-004 Bước 02 — Viết NFR module OrgStructure

**Status:** done
**Output:** `docs/org-structure/nfr.md`

## Kết quả

- 11 NFR theo 6 nhóm: hiệu năng (3), khả năng mở rộng (2), bảo mật (3), bảo trì (3), tương thích (2), quan sát (1)
- Mỗi NFR có ngưỡng đo được (vd: `GET /units` ≤ 500ms với ≤500 đơn vị) và trace FR liên quan
- Trace: OST-FR-001, 003, 009, 011

## Bằng chứng

- File: `docs/org-structure/nfr.md` — 11 NFR, status Draft
- Nguồn: dựa trên `sad.md` bước 01 + `fr.md` của 6 feature
- Review: anh hoangnh không yêu cầu sửa khi trình bày kết quả bước này trong chat 2026-12-02
