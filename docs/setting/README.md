# SET — Module Cài đặt (Setting)

Module quản lý cấu hình ba phạm vi (Platform / tenant / Org): nhóm cài đặt, form nhập, lưu/đọc giá trị với kế thừa phạm vi, khai báo danh mục.

## Feature folders

| Folder | Mô tả | FR | UC | AC |
|---|---|---|---|---|
| `setting-catalog/` | Khai báo danh mục cài đặt (dev-time) | FR-007 | UC-003 | AC-023..025 |
| `setting-ui/` | Danh sách nhóm + form nhập | FR-001, FR-002 | UC-001, UC-002, UC-005 | AC-001..005 |
| `setting-persistence/` | Lưu / cập nhật / xoá giá trị | FR-003, FR-005, FR-006 | UC-001, UC-002, UC-005 | AC-006..014, AC-019..022, AC-026 |
| `setting-read/` | Đọc giá trị cài đặt (runtime) | FR-004 | UC-004 | AC-015..018, AC-027 |

## File convention

Mỗi feature folder chứa:

| File | Nội dung | Frontmatter |
|---|---|---|
| `fr.md` | Functional Requirements | `id` (1 FR) hoặc `kind: FR` (nhiều FR) |
| `uc.md` | Use Cases | `kind: UC` |
| `ac.md` | Acceptance Criteria (Gherkin) | `kind: AC` |
| `br.md` | Business Rules liên quan | `kind: BR` |

## Nguồn gốc

Tách từ tài liệu DOC-based:

- `docs/03-modules/setting/DOC-04-business-rules.md`
- `docs/03-modules/setting/DOC-05-use-cases.md`
- `docs/03-modules/setting/DOC-06-srs.md`
- `docs/03-modules/setting/DOC-07-acceptance-criteria.md`

Nội dung giữ nguyên, chỉ tổ chức lại theo feature và thêm YAML frontmatter.
