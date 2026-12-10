# Bước 05 — UC / FR / AC cho cat-core

| Mục | Giá trị |
|-----|---------|
| Owner | business-analyst |
| Status | done |
| Phụ thuộc | 02-br |

## Output

| File | Nội dung |
|------|---------|
| `docs/catalog/cat-core/uc.md` | 9 UC (CAT-UC-001 → 009), 4 actors, fully dressed |
| `docs/catalog/cat-core/fr.md` | 11 FR (CAT-FR-001 → 011), trace UC + BR |
| `docs/catalog/cat-core/ac.md` | 31 AC (CAT-AC-001 → 031), Gherkin, trace FR + BR |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Mỗi UC có actor, mục tiêu, luồng chính, luồng lỗi, luật liên quan | ✅ 9 UC đủ format |
| Mỗi FR trace UC + BR | ✅ 11 FR, mỗi FR có "Để làm gì / Ai dùng / Use case / Luật đi kèm" |
| Mỗi AC có FR+BR trace + Gherkin | ✅ 31 AC, mỗi AC có FR·BR trace + Given/When/Then |
| Coverage: mọi BR có FR tương ứng | ✅ BR-001→034 phủ bởi FR-001→011 |
| Edge case E1-E5 có AC | ✅ AC-013 (E2 con không theo), AC-015 (E4 override thắng System), AC-014 (E5 nhiều Org), AC-018 (E1 cấm ẩn có con), AC-027 (E3 cycle) |
| README cập nhật | ✅ Bảng feature: UC ✅ 9, FR ✅ 11, AC ✅ 31 |
