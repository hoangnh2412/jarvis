---
kind: AC
module: CAT
feature: cat-override
---

# Override và tuỳ chỉnh — Acceptance Criteria

> Chức năng: [FR cat-override](./fr.md). Luật: [BR cat-override](./br.md).

## CAT-FR-004 — Override mục/nhóm

### CAT-AC-010 — Override đổi tên, Id gốc giữ nguyên

- FR: `CAT-FR-004` · BR: `CAT-BR-008`, `CAT-BR-009`

```gherkin
Given System có mục "GĐ" (Id=A02) tên "Giám đốc"
When Org A tạo override mục "GĐ" tên "Giám đốc điều hành"
Then truy vấn cho Org A trả: Id=A02, tên="Giám đốc điều hành"
And truy vấn cho Org B (không override) trả: Id=A02, tên="Giám đốc"
```

### CAT-AC-011 — Override nhóm đổi tên, không đổi parentGroupCode

- FR: `CAT-FR-004` · BR: `CAT-BR-008`

```gherkin
Given System có nhóm "JOB_STEP" (parentGroupCode="JOB_GRADE")
When Tenant T override nhóm "JOB_STEP" đổi tên "Bậc lương"
Then truy vấn cho Tenant T trả nhóm tên "Bậc lương", parentGroupCode vẫn "JOB_GRADE"
```

### CAT-AC-012 — Override đổi vị trí trong cây

- FR: `CAT-FR-004` · BR: `CAT-BR-023`

```gherkin
Given System có cây: TGĐ → GĐ → TP
When Org A override "TP" đổi parent = TGĐ (ngang hàng GĐ)
Then truy vấn cho Org A trả: TP.parentId = Id(TGĐ)
And GĐ vẫn con TGĐ (không bị ảnh hưởng)
```

### CAT-AC-013 — Override ảnh hưởng 1 mục, con không theo

- FR: `CAT-FR-004` · BR: `CAT-BR-016`

```gherkin
Given System có cây: TGĐ → GĐ → TP, PGĐ
When Org A override "GĐ" đổi parent = null (tách thành gốc)
Then truy vấn cho Org A: GĐ.parentId = null
And TP.parentId = Id(GĐ) (vẫn con GĐ, không di chuyển)
And PGĐ.parentId = Id(GĐ) (vẫn con GĐ)
```

### CAT-AC-014 — Nhiều Org override cùng mục, độc lập

- FR: `CAT-FR-004` · BR: `CAT-BR-018`

```gherkin
Given System có mục "GĐ" (Id=A02)
And Org A override tên "Giám đốc ĐH"
And Org B override tên "Director"
When truy vấn cho Org A
Then trả: Id=A02, tên="Giám đốc ĐH"
When truy vấn cho Org B
Then trả: Id=A02, tên="Director"
```

### CAT-AC-015 — Override thắng khi tầng gốc đổi tên

- FR: `CAT-FR-004` · BR: `CAT-BR-017`

```gherkin
Given System có mục "GĐ" tên "Giám đốc"
And Org A override tên "Giám đốc ĐH"
When Platform admin đổi mục System "GĐ" thành "Giám đốc công ty"
Then truy vấn cho Org A vẫn trả "Giám đốc ĐH" (override thắng)
When Org A revert override
Then truy vấn cho Org A trả "Giám đốc công ty" (tên mới System)
```

## CAT-FR-005 — Ẩn / vô hiệu hoá mục

### CAT-AC-016 — Ẩn mục thành công

- FR: `CAT-FR-005` · BR: `CAT-BR-010`

```gherkin
Given System có mục "PGĐ" (không có con trong cây)
And consumer không đang dùng mục "PGĐ"
When Org A ẩn mục "PGĐ"
Then truy vấn cho Org A không trả mục "PGĐ"
And truy vấn cho Org B vẫn trả mục "PGĐ"
```

### CAT-AC-017 — Vô hiệu hoá mục thành công

- FR: `CAT-FR-005` · BR: `CAT-BR-011`

```gherkin
Given System có mục "NV" tên "Nhân viên"
When Org A vô hiệu hoá mục "NV"
Then truy vấn cho Org A trả mục "NV" với isActive = false
And dropdown không cho chọn mục "NV" cho bản ghi mới
```

### CAT-AC-018 — Cấm ẩn mục có con

- FR: `CAT-FR-005` · BR: `CAT-BR-015`

```gherkin
Given cây effective Org A: GĐ → TP, PGĐ
When Org A ẩn mục "GĐ" (có con TP và PGĐ)
Then hệ thống từ chối "Không thể ẩn — phải ẩn mục con trước"
```

### CAT-AC-019 — Consumer đang dùng → chặn vô hiệu hoá

- FR: `CAT-FR-005` · BR: `CAT-BR-029`

```gherkin
Given module OST có thành viên gắn chức vụ "TP"
And OST đã đăng ký ICatalogUsageChecker
When Org A vô hiệu hoá mục "TP"
Then hệ thống từ chối "Không thể vô hiệu hoá — đang được sử dụng bởi Cơ cấu tổ chức"
```

## CAT-FR-006 — Revert override

### CAT-AC-020 — Revert override thành công

- FR: `CAT-FR-006` · BR: `CAT-BR-012`

```gherkin
Given Org A có override mục "GĐ" tên "Giám đốc ĐH"
When Org A revert override mục "GĐ"
Then bản ghi override có DeletedAt != null
And truy vấn cho Org A trả mục "GĐ" tên "Giám đốc" (System gốc)
And Id vẫn = Id System (không đổi)
```
