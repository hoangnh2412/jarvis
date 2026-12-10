# Bước 01 — ADR quyết định thiết kế module Catalog

| Mục | Giá trị |
|-----|---------|
| Owner | solution-architect |
| Status | done |
| Skill | — (viết trực tiếp từ thảo luận) |

## Output

- `docs/_shared/adr/2026-12-04_platform_catalog-module.md`

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Mỗi nhóm quyết định (D/S/H/C/M/A/P/B/E) có: bối cảnh, options, ví dụ, quyết định, lý do | ✅ 9 nhóm, mỗi nhóm có bối cảnh + options + quyết định |
| PA3b có ví dụ DB + response minh hoạ | ✅ §S1: bảng DB 6 items System + override row + merge logic + JSON response |
| Shadow/override/hierarchy có ví dụ cây chức vụ | ✅ Cây TGĐ→GĐ→PGĐ→TP→PP→NV xuyên suốt S1, H5, E1-E5 |
| Edge case E1-E5 có ví dụ | ✅ Mỗi case có ví dụ DB + effective tree |
| Trỏ DEC-REQ-009, ADR Orgs, ADR OrgStructure | ✅ Header "Liên quan" |

## Ghi chú

- ADR hiện thiếu evidence **quá trình thảo luận** (hành trình shadow → PA3b, câu hỏi anh đặt dẫn đến thay đổi hướng). Cần bổ sung nếu anh yêu cầu.
