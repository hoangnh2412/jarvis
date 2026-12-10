---
kind: AC
module: CAT
feature: cat-management
---

# Quản lý nhóm và mục — Acceptance Criteria

> Chức năng: [FR cat-management](./fr.md). Luật: [BR cat-management](./br.md).

## CAT-FR-001 — Quản lý nhóm danh mục

### CAT-AC-001 — Tạo nhóm thành công

- FR: `CAT-FR-001` · BR: `CAT-BR-002`, `CAT-BR-005`

```gherkin
Given Platform admin đang quản lý danh mục
When tạo nhóm mã "ROOM_TYPE", tên "Loại phòng họp"
Then nhóm "ROOM_TYPE" xuất hiện trong danh sách nhóm scope System
```

### CAT-AC-002 — Mã nhóm trùng trong cùng scope → lỗi

- FR: `CAT-FR-001` · BR: `CAT-BR-024`

```gherkin
Given đã có nhóm "ROOM_TYPE" ở scope System
When Platform admin tạo nhóm mã "ROOM_TYPE" ở scope System
Then hệ thống báo lỗi "Mã nhóm đã tồn tại"
```

### CAT-AC-003 — Nhóm isSystem không xoá được

- FR: `CAT-FR-001` · BR: `CAT-BR-032`

```gherkin
Given nhóm "JOB_POSITION" có isSystem = true
When Platform admin xoá nhóm "JOB_POSITION"
Then hệ thống từ chối "Không thể xoá nhóm hệ thống"
```

## CAT-FR-002 — Quản lý mục danh mục

### CAT-AC-004 — Tạo mục thành công

- FR: `CAT-FR-002` · BR: `CAT-BR-003`, `CAT-BR-005`

```gherkin
Given nhóm "JOB_TITLE" tồn tại
When Org admin tạo mục mã "CVCC", tên "Chuyên viên cao cấp" trong nhóm "JOB_TITLE"
Then mục "CVCC" xuất hiện trong danh sách mục nhóm "JOB_TITLE" ở scope Org
```

### CAT-AC-005 — Mã mục trùng trong cùng (nhóm, scope) → lỗi

- FR: `CAT-FR-002` · BR: `CAT-BR-025`

```gherkin
Given nhóm "JOB_TITLE" đã có mục mã "KS" ở scope Org A
When Org A admin tạo mục mã "KS" trong nhóm "JOB_TITLE"
Then hệ thống báo lỗi "Mã mục đã tồn tại trong nhóm"
```

### CAT-AC-006 — Mã mục không đổi sau khi tạo

- FR: `CAT-FR-002` · BR: `CAT-BR-026`

```gherkin
Given mục "KS" đã tồn tại
When admin sửa mục, cố đổi mã từ "KS" sang "KS2"
Then hệ thống từ chối "Mã mục không đổi sau khi tạo"
```

## CAT-FR-007 — Xoá mục/nhóm

### CAT-AC-021 — Xoá mục chưa reference thành công

- FR: `CAT-FR-007` · BR: `CAT-BR-013`

```gherkin
Given Org A có mục "TN_AI" (Trưởng nhóm AI) do Org A tự tạo
And không có consumer nào đang dùng mục "TN_AI"
When Org A xoá mục "TN_AI"
Then mục có DeletedAt != null
And truy vấn cho Org A không trả mục "TN_AI"
```

### CAT-AC-022 — Xoá mục gốc đã reference → chặn

- FR: `CAT-FR-007` · BR: `CAT-BR-013`

```gherkin
Given mục "TP" (System) đang được module OST tham chiếu (member gắn chức vụ TP)
When Platform admin xoá mục "TP"
Then hệ thống từ chối "Không thể xoá — đang được sử dụng"
```

### CAT-AC-023 — Không xoá mục scope cao hơn

- FR: `CAT-FR-007` · BR: `CAT-BR-014`

```gherkin
Given mục "GĐ" thuộc scope System
When Org admin cố xoá mục "GĐ"
Then hệ thống từ chối "Không thể xoá mục của tầng khác"
```

## CAT-FR-008 — Phân cấp nhóm (inter-group)

### CAT-AC-024 — Nhóm con trỏ nhóm cha, item bắt buộc trỏ item cha

- FR: `CAT-FR-008` · BR: `CAT-BR-019`

```gherkin
Given nhóm "JOB_STEP" có parentGroupCode = "JOB_GRADE"
When admin tạo mục "B1" trong nhóm "JOB_STEP" mà không chọn mục cha ở nhóm "JOB_GRADE"
Then hệ thống từ chối "Nhóm con bắt buộc chọn mục ở nhóm cha"
```

### CAT-AC-025 — Nhóm cha chỉ 1 cấp

- FR: `CAT-FR-008` · BR: `CAT-BR-019`

```gherkin
Given nhóm "JOB_STEP" có parentGroupCode = "JOB_GRADE"
When admin tạo nhóm "SUB_STEP" với parentGroupCode = "JOB_STEP"
Then hệ thống từ chối "Chỉ cho phép 1 cấp nhóm cha"
```

## CAT-FR-009 — Phân cấp mục (intra-group)

### CAT-AC-026 — Đặt mục cha trong cùng nhóm

- FR: `CAT-FR-009` · BR: `CAT-BR-020`

```gherkin
Given nhóm "JOB_POSITION" có mục "GĐ" và "TP"
When admin đặt "TP" cha = "GĐ"
Then truy vấn trả: TP.parentInGroupItemId = Id(GĐ)
```

### CAT-AC-027 — Vòng lặp cha-con → từ chối

- FR: `CAT-FR-009` · BR: `CAT-BR-022`

```gherkin
Given cây: TGĐ → GĐ → TP
When admin đặt "TGĐ" cha = "TP"
Then hệ thống từ chối "Không thể đặt — tạo vòng lặp"
```

### CAT-AC-028 — Override đổi vị trí cây, con không theo

- FR: `CAT-FR-009` · BR: `CAT-BR-023`, `CAT-BR-016`

```gherkin
Given System có cây: TGĐ → GĐ → TP → PP
When Org A override "TP" đổi parent = TGĐ
Then truy vấn cho Org A: TP.parentId = Id(TGĐ)
And PP.parentId = Id(TP) (PP vẫn con TP, không di chuyển)
```

## CAT-FR-011 — Kiểm tra sử dụng

### CAT-AC-030 — Consumer đăng ký checker, chặn khi đang dùng

- FR: `CAT-FR-011` · BR: `CAT-BR-029`

```gherkin
Given module OST đăng ký ICatalogUsageChecker
And OST có thành viên gắn chức vụ "GĐ"
When admin ẩn mục "GĐ"
Then hệ thống gọi ICatalogUsageChecker → OST trả "đang dùng"
Then hệ thống từ chối "Đang được sử dụng bởi module Cơ cấu tổ chức"
```

### CAT-AC-031 — Không consumer nào đang dùng → cho phép

- FR: `CAT-FR-011` · BR: `CAT-BR-029`

```gherkin
Given module OST đăng ký ICatalogUsageChecker
And không có thành viên nào gắn chức vụ "PGĐ"
When admin ẩn mục "PGĐ" (không có con)
Then hệ thống gọi ICatalogUsageChecker → OST trả "không dùng"
Then mục "PGĐ" được ẩn thành công
```
