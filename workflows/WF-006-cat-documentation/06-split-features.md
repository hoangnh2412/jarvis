# Bước 06 — Tách cat-core thành 4 feature folder

| Mục | Giá trị |
|-----|---------|
| Owner | business-analyst |
| Status | done |

## Output

| Folder | br | uc | fr | ac |
|--------|----|----|----|----|
| `cat-management/` | ✅ BR-001–005, 019–026, 027–028, 030–031, 034 | ✅ 5 UC | ✅ 6 FR | ✅ 14 AC |
| `cat-override/` | ✅ BR-008–018, 029 | ✅ 3 UC | ✅ 3 FR | ✅ 11 AC |
| `cat-query/` | ✅ BR-006, 007, 009 | ✅ 1 UC | ✅ 1 FR | ✅ 3 AC |
| `cat-seed/` | ✅ BR-032, 033 | — (system) | ✅ 1 FR | ✅ 1 AC |

- `docs/catalog/sad.md` — SAD chuyển lên module-level
- `docs/catalog/README.md` — cập nhật 4 features + SAD link
- `docs/catalog/cat-core/` — xoá

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| 4 feature folder theo đề xuất đã duyệt | ✅ cat-management, cat-override, cat-query, cat-seed |
| Mỗi feature có br/uc/fr/ac đúng phân bổ | ✅ 15 file (cat-seed không có uc) |
| SAD module-level | ✅ docs/catalog/sad.md |
| cat-core/ xoá sạch | ✅ |
| README cập nhật bảng features | ✅ |
| ID không đổi | ✅ Giữ nguyên CAT-BR/UC/FR/AC-NNN |
