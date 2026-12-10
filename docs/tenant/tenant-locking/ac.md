---
kind: ac
module: TEN
feature: tenant-locking
status: draft
---

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC           | Tên ngắn                                            | FR     | BR             | Loại     | Tag |
| ------------ | --------------------------------------------------- | ------ | -------------- | -------- | --- |
| `TEN-AC-015` | Khoá ghi — đăng nhập được, chỉ xem                  | FR-003 | BR-005         | Happy    | `[REVIEW]` |
| `TEN-AC-016` | Khoá hẳn — không đăng nhập được                     | FR-003 | BR-005         | Happy    | `[REVIEW]` |
| `TEN-AC-017` | Không xoá tenant                                    | FR-003 | BR-005         | Negative | `[REVIEW]` |
| `TEN-AC-018` | Khoá lan xuống tenant con                           | FR-003 | BR-006         | Happy    | `[REVIEW]` |
| `TEN-AC-019` | Mức thật = mức cao nhất trên chuỗi                  | FR-003 | BR-006         | Happy    | `[REVIEW]` |
| `TEN-AC-020` | Mở khoá cha — con trở về mức riêng                  | FR-003 | BR-006         | Happy    | `[REVIEW]` |
| `TEN-AC-021` | Khoá lan xuống Org trong tenant                     | FR-003 | BR-006         | Happy    | `[REVIEW]` |
| `TEN-AC-022` | Hiệu lực từ lần đăng nhập kế                        | FR-003 | BR-007         | Happy    | `[REVIEW]` |
| `TEN-AC-023` | Quản trị tenant khoá chi nhánh con trong nhánh mình | FR-003 | BR-014         | Happy    | `[REVIEW]` |
| `TEN-AC-024` | Quản trị tenant khoá ngoài nhánh → từ chối          | FR-003 | BR-014         | Negative | `[REVIEW]` |
| `TEN-AC-025` | Đội vận hành khoá bất kỳ tenant                     | FR-003 | BR-005, BR-014 | Happy    | `[REVIEW]` |

**Chi tiết — theo FR "Khoá / mở khoá tenant" (xem `fr.md`)**

### TEN-AC-015 — Khoá ghi — đăng nhập được, chỉ xem

- FR: `TEN-FR-003` · BR: `TEN-BR-005`

```gherkin
Given tenant A đang hoạt động bình thường
When đội vận hành khoá ghi tenant A
Then người dùng trong A đăng nhập được nhưng chỉ xem, không sửa được dữ liệu
```

### TEN-AC-016 — Khoá hẳn — không đăng nhập được

- FR: `TEN-FR-003` · BR: `TEN-BR-005`

```gherkin
Given tenant A đang hoạt động bình thường
When đội vận hành khoá hẳn tenant A
Then người dùng trong A không đăng nhập được
```

### TEN-AC-017 — Không xoá tenant

- FR: `TEN-FR-003` · BR: `TEN-BR-005`

```gherkin
Given tenant A tồn tại
When cố xoá tenant A
Then hệ thống không cho xoá — chỉ có khoá ghi hoặc khoá hẳn
```

### TEN-AC-018 — Khoá lan xuống tenant con

- FR: `TEN-FR-003` · BR: `TEN-BR-006`

```gherkin
Given cây tenant: A → X → Y, tất cả đang không khoá
When khoá ghi A
Then X và Y cũng bị khoá ghi
And người dùng trong X, Y đăng nhập được nhưng chỉ xem
```

### TEN-AC-019 — Mức thật = mức cao nhất trên chuỗi

- FR: `TEN-FR-003` · BR: `TEN-BR-006`

```gherkin
Given A khoá ghi, X (con A) tự khoá hẳn riêng
Then mức khoá thật của X = khoá hẳn (mức cao hơn thắng)
And người dùng trong X không đăng nhập được
```

### TEN-AC-020 — Mở khoá cha — con trở về mức riêng

- FR: `TEN-FR-003` · BR: `TEN-BR-006`

```gherkin
Given A khoá ghi, X (con A) tự khoá hẳn riêng, Y (con A) không khoá riêng
  And X, Y đều đang bị ảnh hưởng bởi khoá của A
When mở khoá A
Then Y trở về không khoá (vì Y không có mức riêng)
And X vẫn khoá hẳn (mức riêng của X)
```

### TEN-AC-021 — Khoá lan xuống Org trong tenant

- FR: `TEN-FR-003` · BR: `TEN-BR-006`

```gherkin
Given tenant A có Org "Cửa hàng 1", A không khoá
When khoá ghi A
Then Org "Cửa hàng 1" cũng bị khoá ghi theo tenant A
```

### TEN-AC-022 — Hiệu lực từ lần đăng nhập kế

- FR: `TEN-FR-003` · BR: `TEN-BR-007`

```gherkin
Given người dùng U đang có phiên mở ở tenant A
When khoá ghi (hoặc khoá hẳn) tenant A
Then phiên hiện tại của U không bị ngắt ngay
And U thấy khoá khi đăng nhập lại hoặc làm mới phiên
```

### TEN-AC-023 — Quản trị tenant khoá chi nhánh con trong nhánh mình

- FR: `TEN-FR-003` · BR: `TEN-BR-014`

```gherkin
Given quản trị tenant A đăng nhập, X là chi nhánh con trong nhánh A
When khoá ghi X
Then hệ thống khoá X thành công
And khoá lan xuống mọi tenant con và Org bên trong X
```

### TEN-AC-024 — Quản trị tenant khoá ngoài nhánh → từ chối

- FR: `TEN-FR-003` · BR: `TEN-BR-014`

```gherkin
Given quản trị tenant A đăng nhập, tenant B không thuộc nhánh A
When cố khoá B
Then hệ thống từ chối — chỉ khoá được chi nhánh con trong nhánh mình
```

### TEN-AC-025 — Đội vận hành khoá bất kỳ tenant

- FR: `TEN-FR-003` · BR: `TEN-BR-005`, `TEN-BR-014`

```gherkin
Given đội vận hành đang ở site Platform
When khoá (ghi hoặc hẳn) tenant bất kỳ
Then hệ thống cho phép — đội vận hành khoá được ở mọi nhánh
```
