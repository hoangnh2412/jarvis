---
kind: TC
module: CAT
feature: cat-override
version: "—"
status: Draft
traces:
  tests:
    - CAT-AC-010
    - CAT-AC-011
    - CAT-AC-012
    - CAT-AC-013
    - CAT-AC-014
    - CAT-AC-015
    - CAT-AC-016
    - CAT-AC-017
    - CAT-AC-018
    - CAT-AC-019
    - CAT-AC-020
---

# Override và tuỳ chỉnh — Test Cases

> AC: [ac.md](./ac.md). FR: [fr.md](./fr.md). BR: [br.md](./br.md).

## FR-004 — Override mục/nhóm

### CAT-TC-021 — Override mục đổi tên, Id gốc giữ nguyên

- **Trace:** `CAT-AC-010`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có mục "GĐ" (Id=A02) tên "Giám đốc".

```gherkin
Given System có mục "GĐ" (Id=A02) tên "Giám đốc"
When Org A tạo override mục "GĐ" tên "Giám đốc điều hành"
Then truy vấn cho Org A trả: Id=A02, tên="Giám đốc điều hành"
And truy vấn cho Org B (không override) trả: Id=A02, tên="Giám đốc"
```

### CAT-TC-022 — Override nhóm đổi tên, parentGroupCode không đổi

- **Trace:** `CAT-AC-011`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có nhóm "JOB_STEP" (parentGroupCode="JOB_GRADE").

```gherkin
Given System có nhóm "JOB_STEP" (parentGroupCode="JOB_GRADE")
When Tenant T override nhóm "JOB_STEP" đổi tên "Bậc lương"
Then truy vấn cho Tenant T trả nhóm tên "Bậc lương"
And parentGroupCode vẫn "JOB_GRADE" (không đổi)
```

### CAT-TC-023 — Override đổi vị trí trong cây

- **Trace:** `CAT-AC-012`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System có cây: TGĐ → GĐ → TP.

```gherkin
Given System có cây: TGĐ → GĐ → TP
When Org A override "TP" đổi parent = TGĐ (ngang hàng GĐ)
Then truy vấn cho Org A trả: TP.parentId = Id(TGĐ)
And GĐ vẫn con TGĐ (không bị ảnh hưởng)
```

### CAT-TC-024 — Override ảnh hưởng 1 mục, con không theo

- **Trace:** `CAT-AC-013`
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** System: TGĐ → GĐ → TP, PGĐ.

```gherkin
Given System có cây: TGĐ → GĐ → TP, PGĐ
When Org A override "GĐ" đổi parent = null (tách thành gốc)
Then truy vấn cho Org A: GĐ.parentId = null
And TP.parentId = Id(GĐ) (vẫn con GĐ, không di chuyển)
And PGĐ.parentId = Id(GĐ) (vẫn con GĐ)
```

### CAT-TC-025 — Nhiều Org override cùng mục, độc lập

- **Trace:** `CAT-AC-014`
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** System có mục "GĐ" (Id=A02). Org A và Org B đều override.

```gherkin
Given System có mục "GĐ" (Id=A02)
And Org A override tên "Giám đốc ĐH"
And Org B override tên "Director"
When truy vấn cho Org A
Then trả: Id=A02, tên="Giám đốc ĐH"
When truy vấn cho Org B
Then trả: Id=A02, tên="Director"
When Org A xoá override
Then truy vấn cho Org A trả "Giám đốc" (System gốc)
And truy vấn cho Org B vẫn trả "Director"
```

### CAT-TC-026 — Override thắng khi tầng gốc đổi tên

- **Trace:** `CAT-AC-015`
- **Layer:** Integration · **Path:** Edge · **Priority:** Must
- **Precondition:** System "GĐ" tên "Giám đốc", Org A override "Giám đốc ĐH".

```gherkin
Given System có mục "GĐ" tên "Giám đốc"
And Org A override tên "Giám đốc ĐH"
When Platform admin đổi mục System "GĐ" thành "Giám đốc công ty"
Then truy vấn cho Org A vẫn trả "Giám đốc ĐH" (override thắng)
When Org A revert override
Then truy vấn cho Org A trả "Giám đốc công ty" (tên mới System)
```

### CAT-TC-027 — Override đổi parent tạo vòng lặp → từ chối

- **Trace:** `CAT-AC-012` (negative)
- **Layer:** Unit · **Path:** Negative · **Priority:** Must
- **Precondition:** System: TGĐ → GĐ → TP.

```gherkin
Given System có cây: TGĐ → GĐ → TP
When Org A override "TGĐ" đổi parent = TP
Then hệ thống từ chối "Không thể đặt — tạo vòng lặp"
```

## FR-005 — Ẩn / vô hiệu hoá mục

### CAT-TC-028 — Ẩn mục thành công

- **Trace:** `CAT-AC-016`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System "PGĐ" không có con, consumer không dùng.

```gherkin
Given System có mục "PGĐ" (không có con trong cây)
And consumer không đang dùng mục "PGĐ"
When Org A ẩn mục "PGĐ"
Then truy vấn cho Org A không trả mục "PGĐ"
And truy vấn cho Org B vẫn trả mục "PGĐ"
```

### CAT-TC-029 — Vô hiệu hoá mục thành công

- **Trace:** `CAT-AC-017`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** System "NV" tên "Nhân viên".

```gherkin
Given System có mục "NV" tên "Nhân viên"
When Org A vô hiệu hoá mục "NV"
Then truy vấn cho Org A trả mục "NV" với isActive = false
And dropdown không cho chọn mục "NV" cho bản ghi mới
```

### CAT-TC-030 — Cấm ẩn mục có con

- **Trace:** `CAT-AC-018`
- **Layer:** Unit · **Path:** Negative · **Priority:** Must
- **Precondition:** Effective tree Org A: GĐ → TP, PGĐ.

```gherkin
Given cây effective Org A: GĐ → TP, PGĐ
When Org A ẩn mục "GĐ" (có con TP và PGĐ)
Then hệ thống từ chối "Không thể ẩn — phải ẩn mục con trước"
```

### CAT-TC-031 — Ẩn từ lá lên — ẩn con trước rồi mới ẩn cha

- **Trace:** `CAT-AC-018` (positive after negative)
- **Layer:** Integration · **Path:** Happy · **Priority:** Should
- **Precondition:** Effective tree Org A: GĐ → TP, PGĐ. Consumer không dùng TP, PGĐ, GĐ.

```gherkin
Given cây effective Org A: GĐ → TP, PGĐ
And consumer không dùng TP, PGĐ, GĐ
When Org A ẩn mục "TP" rồi "PGĐ"
Then thành công — GĐ không còn con
When Org A ẩn mục "GĐ"
Then thành công — GĐ đã không có con
```

### CAT-TC-032 — Consumer đang dùng → chặn vô hiệu hoá

- **Trace:** `CAT-AC-019`
- **Layer:** Integration · **Path:** Negative · **Priority:** Must
- **Precondition:** OST đăng ký ICatalogUsageChecker, member gắn "TP".

```gherkin
Given module OST có thành viên gắn chức vụ "TP"
And OST đã đăng ký ICatalogUsageChecker
When Org A vô hiệu hoá mục "TP"
Then hệ thống từ chối "Không thể vô hiệu hoá — đang được sử dụng bởi Cơ cấu tổ chức"
```

## FR-006 — Revert override

### CAT-TC-033 — Revert override thành công

- **Trace:** `CAT-AC-020`
- **Layer:** Integration · **Path:** Happy · **Priority:** Must
- **Precondition:** Org A có override mục "GĐ" tên "Giám đốc ĐH".

```gherkin
Given Org A có override mục "GĐ" tên "Giám đốc ĐH"
When Org A revert override mục "GĐ"
Then bản ghi override có DeletedAt != null
And truy vấn cho Org A trả mục "GĐ" tên "Giám đốc" (System gốc)
And Id vẫn = Id System (không đổi)
```

### CAT-TC-034 — Revert override ẩn → mục hiện lại

- **Trace:** `CAT-AC-020` (variant)
- **Layer:** Integration · **Path:** Happy · **Priority:** Should
- **Precondition:** Org A có override ẩn mục "PGĐ".

```gherkin
Given Org A có override ẩn mục "PGĐ" (isHidden = true)
When Org A revert override mục "PGĐ"
Then truy vấn cho Org A trả mục "PGĐ" (hiện lại từ System)
```
