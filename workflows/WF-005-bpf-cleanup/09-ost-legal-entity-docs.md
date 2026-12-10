# Step 09 — OST ost-legal-entity UC/FR/AC cập nhật trỏ BPF

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | UC/FR/AC trỏ BPF-BR thay OST-BR-010/011/012 | ✅ | Traces trong frontmatter đổi sang BPF-BR-001, BPF-BR-003 |
| 2 | Hoặc đánh dấu deprecated nếu UC/FR/AC không còn ý nghĩa | ✅ | Cả 3 file đánh ~~strikethrough~~ + "DEPRECATED" trong title |

## Thay đổi

### `docs/org-structure/ost-legal-entity/uc.md`
- Title: ~~OST-UC-005 — Quản lý pháp nhân~~ → DEPRECATED
- Traces: `OST-BR-010..012` → `BPF-BR-001`, `BPF-BR-003`
- Body: mapping UC cũ → BPF UC mới (BPF-UC-002, BPF-UC-003)
- Vô hiệu hoá: ghi "Đã loại bỏ"

### `docs/org-structure/ost-legal-entity/fr.md`
- Title: ~~OST-FR-005~~ → DEPRECATED
- Traces: đổi sang BPF-BR
- Body: mapping FR cũ → BPF FR mới (BPF-FR-001..003)

### `docs/org-structure/ost-legal-entity/ac.md`
- Title: DEPRECATED
- Bảng mapping 6 AC cũ (OST-AC-015..020) → AC BPF thay thế hoặc "Đã loại bỏ"

## Ghi chú

- `br.md` đã được đánh deprecated ở phiên trước (DEC-REQ-010)
- Không xoá file — giữ để trace history
