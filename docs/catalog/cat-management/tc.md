---
kind: TC
module: CAT
feature: cat-management
version: "—"
status: Draft
traces:
  tests:
    - CAT-AC-001
    - CAT-AC-002
    - CAT-AC-003
    - CAT-AC-004
    - CAT-AC-005
    - CAT-AC-006
    - CAT-AC-021
    - CAT-AC-022
    - CAT-AC-023
    - CAT-AC-024
    - CAT-AC-025
    - CAT-AC-026
    - CAT-AC-027
    - CAT-AC-028
    - CAT-AC-030
    - CAT-AC-031
---

# Quản lý nhóm và mục — Test Cases

> AC: [ac.md](./ac.md). FR: [fr.md](./fr.md). BR: [br.md](./br.md).

## FR-001 — Quản lý nhóm danh mục

### CAT-TC-001 — Tạo nhóm thành công

- **Trace:** `CAT-AC-001`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Platform admin đăng nhập scope System.

```gherkin
Given Platform admin đang quản lý danh mục
When tạo nhóm mã "ROOM_TYPE", tên "Loại phòng họp"
Then nhóm "ROOM_TYPE" xuất hiện trong danh sách nhóm scope System
And nhóm có mã, tên, sortOrder = 0, isSystem = false
```

### CAT-TC-002 — Tạo nhóm ở scope Org

- **Trace:** `CAT-AC-001`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Org admin đăng nhập.

```gherkin
Given Org admin đang quản lý danh mục
When tạo nhóm mã "MEETING_ROOM", tên "Loại phòng họp" ở scope Org
Then nhóm "MEETING_ROOM" xuất hiện ở scope Org
And Org khác không thấy nhóm "MEETING_ROOM"
```

### CAT-TC-003 — Mã nhóm trùng trong cùng scope → lỗi

- **Trace:** `CAT-AC-002`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Nhóm "ROOM_TYPE" đã tồn tại ở scope System.

```gherkin
Given đã có nhóm "ROOM_TYPE" ở scope System
When Platform admin tạo nhóm mã "ROOM_TYPE" ở scope System
Then hệ thống báo lỗi "Mã nhóm đã tồn tại"
```

### CAT-TC-004 — Cùng mã nhóm ở scope khác = OK (override)

- **Trace:** `CAT-AC-002` (boundary)
- **Layer:** Integration · **Path:** Edge · **Priority:** Should
- **Precondition:** Nhóm "JOB_POSITION" tồn tại ở scope System.

```gherkin
Given nhóm "JOB_POSITION" đã có ở scope System
When Tenant T tạo nhóm mã "JOB_POSITION" ở scope Tenant
Then hệ thống tạo thành công (override nhóm)
And truy vấn cho Tenant T trả nhóm "JOB_POSITION" với data của Tenant T
```

### CAT-TC-005 — Nhóm isSystem không xoá được

- **Trace:** `CAT-AC-003`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Nhóm "JOB_POSITION" có isSystem = true (seed).

```gherkin
Given nhóm "JOB_POSITION" có isSystem = true
When Platform admin xoá nhóm "JOB_POSITION"
Then hệ thống từ chối "Không thể xoá nhóm hệ thống"
```

## FR-002 — Quản lý mục danh mục

### CAT-TC-006 — Tạo mục thành công

- **Trace:** `CAT-AC-004`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Nhóm "JOB_TITLE" tồn tại.

```gherkin
Given nhóm "JOB_TITLE" tồn tại
When Org admin tạo mục mã "CVCC", tên "Chuyên viên cao cấp" trong nhóm "JOB_TITLE"
Then mục "CVCC" xuất hiện trong danh sách mục nhóm "JOB_TITLE" ở scope Org
And mục có isActive = true, isHidden = false
```

### CAT-TC-007 — Mã mục trùng trong cùng (nhóm, scope) → lỗi

- **Trace:** `CAT-AC-005`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Nhóm "JOB_TITLE" đã có mục mã "KS" ở scope Org A.

```gherkin
Given nhóm "JOB_TITLE" đã có mục mã "KS" ở scope Org A
When Org A admin tạo mục mã "KS" trong nhóm "JOB_TITLE"
Then hệ thống báo lỗi "Mã mục đã tồn tại trong nhóm"
```

### CAT-TC-008 — Cùng mã mục trong group khác = OK

- **Trace:** `CAT-AC-005` (boundary)
- **Layer:** Integration · **Path:** Edge · **Priority:** Should
- **Precondition:** Mục mã "SENIOR" tồn tại trong nhóm "JOB_GRADE".

```gherkin
Given nhóm "JOB_GRADE" có mục mã "SENIOR"
When admin tạo mục mã "SENIOR" trong nhóm "JOB_POSITION"
Then hệ thống tạo thành công (mã unique chỉ trong cùng nhóm + scope)
```

### CAT-TC-009 — Mã mục không đổi sau khi tạo

- **Trace:** `CAT-AC-006`
- **Layer:** Unit · **Path:** Negative · **Priority:** Must
- **Precondition:** Mục "KS" đã tồn tại.

```gherkin
Given mục "KS" đã tồn tại
When admin sửa mục, cố đổi mã từ "KS" sang "KS2"
Then hệ thống từ chối "Mã mục không đổi sau khi tạo"
```

## FR-007 — Xoá mục/nhóm

### CAT-TC-010 — Xoá mục chưa reference thành công

- **Trace:** `CAT-AC-021`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Org A có mục "TN_AI" tự tạo, không consumer nào dùng.

```gherkin
Given Org A có mục "TN_AI" (Trưởng nhóm AI) do Org A tự tạo
And không có consumer nào đang dùng mục "TN_AI"
When Org A xoá mục "TN_AI"
Then mục có DeletedAt != null
And truy vấn cho Org A không trả mục "TN_AI"
```

### CAT-TC-011 — Xoá mục gốc đã reference → chặn

- **Trace:** `CAT-AC-022`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Module OST có member gắn chức vụ "TP" (System).

```gherkin
Given mục "TP" (System) đang được module OST tham chiếu
When Platform admin xoá mục "TP"
Then hệ thống từ chối "Không thể xoá — đang được sử dụng"
```

### CAT-TC-012 — Không xoá mục scope cao hơn

- **Trace:** `CAT-AC-023`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Mục "GĐ" thuộc scope System. Org admin đăng nhập.

```gherkin
Given mục "GĐ" thuộc scope System
When Org admin cố xoá mục "GĐ"
Then hệ thống từ chối "Không thể xoá mục của tầng khác"
```

## FR-008 — Phân cấp nhóm (inter-group)

### CAT-TC-013 — Tạo mục nhóm con phải trỏ item nhóm cha

- **Trace:** `CAT-AC-024`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Nhóm "JOB_STEP" (parentGroupCode = "JOB_GRADE").

```gherkin
Given nhóm "JOB_STEP" có parentGroupCode = "JOB_GRADE"
When admin tạo mục "B1" trong nhóm "JOB_STEP" mà không chọn mục cha ở nhóm "JOB_GRADE"
Then hệ thống từ chối "Nhóm con bắt buộc chọn mục ở nhóm cha"
```

### CAT-TC-014 — Tạo mục nhóm con trỏ đúng item nhóm cha → OK

- **Trace:** `CAT-AC-024`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Nhóm "JOB_STEP" (parentGroupCode = "JOB_GRADE"), nhóm "JOB_GRADE" có mục "G1".

```gherkin
Given nhóm "JOB_STEP" có parentGroupCode = "JOB_GRADE"
And nhóm "JOB_GRADE" có mục "G1"
When admin tạo mục "B1" trong nhóm "JOB_STEP" với parentItemId = Id(G1)
Then mục "B1" tạo thành công, parentItemId trỏ G1
```

### CAT-TC-015 — Nhóm cha chỉ 1 cấp

- **Trace:** `CAT-AC-025`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** Nhóm "JOB_STEP" đã có parentGroupCode = "JOB_GRADE".

```gherkin
Given nhóm "JOB_STEP" có parentGroupCode = "JOB_GRADE"
When admin tạo nhóm "SUB_STEP" với parentGroupCode = "JOB_STEP"
Then hệ thống từ chối "Chỉ cho phép 1 cấp nhóm cha"
```

## FR-009 — Phân cấp mục (intra-group)

### CAT-TC-016 — Đặt mục cha trong cùng nhóm

- **Trace:** `CAT-AC-026`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Nhóm "JOB_POSITION" có mục "GĐ" và "TP".

```gherkin
Given nhóm "JOB_POSITION" có mục "GĐ" và "TP"
When admin đặt "TP" cha = "GĐ"
Then truy vấn trả: TP.parentInGroupItemId = Id(GĐ)
```

### CAT-TC-017 — Vòng lặp cha-con → từ chối

- **Trace:** `CAT-AC-027`
- **Layer:** Unit · **Path:** Negative · **Priority:** Must
- **Precondition:** Cây System: TGĐ → GĐ → TP.

```gherkin
Given cây: TGĐ → GĐ → TP
When admin đặt "TGĐ" cha = "TP"
Then hệ thống từ chối "Không thể đặt — tạo vòng lặp"
```

### CAT-TC-018 — Override đổi vị trí cây, con không theo

- **Trace:** `CAT-AC-028`
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** System: TGĐ → GĐ → TP → PP.

```gherkin
Given System có cây: TGĐ → GĐ → TP → PP
When Org A override "TP" đổi parent = TGĐ
Then truy vấn cho Org A: TP.parentId = Id(TGĐ)
And PP.parentId = Id(TP) (PP vẫn con TP, không di chuyển)
```

## FR-011 — Kiểm tra sử dụng

### CAT-TC-019 — Consumer đang dùng → chặn ẩn

- **Trace:** `CAT-AC-030`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** OST đăng ký ICatalogUsageChecker. OST có member gắn chức vụ "GĐ".

```gherkin
Given module OST đăng ký ICatalogUsageChecker
And OST có thành viên gắn chức vụ "GĐ"
When admin ẩn mục "GĐ"
Then hệ thống gọi ICatalogUsageChecker → OST trả "đang dùng"
And hệ thống từ chối "Đang được sử dụng bởi module Cơ cấu tổ chức"
```

### CAT-TC-020 — Không consumer nào dùng → cho phép ẩn

- **Trace:** `CAT-AC-031`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** OST đăng ký ICatalogUsageChecker. Không member nào gắn "PGĐ". PGĐ không có con.

```gherkin
Given module OST đăng ký ICatalogUsageChecker
And không có thành viên nào gắn chức vụ "PGĐ"
When admin ẩn mục "PGĐ" (không có con)
Then hệ thống gọi ICatalogUsageChecker → OST trả "không dùng"
And mục "PGĐ" được ẩn thành công
```
