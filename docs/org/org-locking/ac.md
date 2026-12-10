---
kind: AC
module: ORG
feature: org-locking
---

# Acceptance Criteria — org-locking

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `ORG-AC-012` | Khoá ghi — đăng nhập được, chỉ xem | FR-003 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-013` | Khoá hẳn — không đăng nhập được | FR-003 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-014` | Không xoá Org | FR-003 | BR-001 | Negative | `[REVIEW]` |
| `ORG-AC-015` | Khoá lan xuống Org con | FR-003 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-016` | Mức thật = mức cao nhất trên chuỗi (Org + tenant) | FR-003 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-017` | Mở khoá — Org con trở về mức riêng | FR-004 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-018` | Mở khoá Org nhưng tenant vẫn khoá | FR-004 | BR-001 | Happy | `[REVIEW]` |
| `ORG-AC-019` | Hiệu lực từ lần đăng nhập kế | FR-003 | BR-007 | Happy | `[REVIEW]` |
| `ORG-AC-031` | Quản trị tenant khoá Org trong nhánh mình | FR-003 | BR-001, BR-009 | Happy | `[OK]` |
| `ORG-AC-032` | Quản trị tenant mở khoá Org trong nhánh mình | FR-004 | BR-001, BR-009 | Happy | `[OK]` |
| `ORG-AC-033` | Quản trị tenant khoá/mở khoá Org ngoài nhánh → từ chối | FR-003, FR-004 | BR-009 | Negative | `[OK]` |

## ORG-AC-012 — Khoá ghi — đăng nhập được, chỉ xem

- FR: `ORG-FR-003` · BR: `ORG-BR-001`

```gherkin
Given Org "Cửa hàng 1" đang hoạt động
When khoá ghi Org "Cửa hàng 1"
Then người dùng Org đăng nhập lần sau chỉ xem, không sửa được dữ liệu
```

## ORG-AC-013 — Khoá hẳn — không đăng nhập được

- FR: `ORG-FR-003` · BR: `ORG-BR-001`

```gherkin
Given Org "Cửa hàng 1" đang hoạt động
When khoá hẳn Org "Cửa hàng 1"
Then người dùng Org không đăng nhập được ở lần đăng nhập kế
```

## ORG-AC-014 — Không xoá Org

- FR: `ORG-FR-003` · BR: `ORG-BR-001`

```gherkin
Given Org "Cửa hàng 1" tồn tại
When cố xoá Org "Cửa hàng 1"
Then hệ thống không cho xoá — chỉ có khoá ghi hoặc khoá hẳn
```

## ORG-AC-015 — Khoá lan xuống Org con

- FR: `ORG-FR-003` · BR: `ORG-BR-001`

```gherkin
Given cây Org: Trụ sở → Chi nhánh 1, cả hai đang không khoá
When khoá ghi "Trụ sở"
Then "Chi nhánh 1" cũng bị khoá ghi (mức thật theo cha)
```

## ORG-AC-016 — Mức thật = mức cao nhất trên chuỗi (Org + tenant)

- FR: `ORG-FR-003` · BR: `ORG-BR-001`

```gherkin
Given tenant A khoá ghi, Org "Cửa hàng 1" trong A tự khoá hẳn riêng
Then mức khoá thật của "Cửa hàng 1" = khoá hẳn (mức cao hơn thắng)
```

## ORG-AC-017 — Mở khoá — Org con trở về mức riêng

- FR: `ORG-FR-004` · BR: `ORG-BR-001`

```gherkin
Given "Trụ sở" khoá ghi, "Chi nhánh 1" (con Trụ sở) không khoá riêng
When mở khoá "Trụ sở"
Then "Chi nhánh 1" trở về không khoá
```

## ORG-AC-018 — Mở khoá Org nhưng tenant vẫn khoá

- FR: `ORG-FR-004` · BR: `ORG-BR-001`

```gherkin
Given tenant A khoá ghi, Org "Cửa hàng 1" trong A cũng khoá ghi
When mở khoá Org "Cửa hàng 1"
Then mức riêng Org = không khoá
But mức thật vẫn khoá ghi (theo tenant A)
```

## ORG-AC-019 — Hiệu lực từ lần đăng nhập kế

- FR: `ORG-FR-003` · BR: `ORG-BR-007`

```gherkin
Given người dùng U đang có phiên mở ở Org "Cửa hàng 1"
When khoá ghi "Cửa hàng 1"
Then phiên hiện tại của U không bị ngắt ngay
And U thấy khoá khi đăng nhập lại hoặc làm mới phiên
```

## ORG-AC-031 — Quản trị tenant khoá Org trong nhánh mình

- FR: `ORG-FR-003` · BR: `ORG-BR-001`, `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập, Org "Cửa hàng 1" thuộc tenant A, đang hoạt động
When khoá ghi Org "Cửa hàng 1"
Then Org chuyển sang khoá ghi, hiệu lực từ lần đăng nhập kế (ORG-BR-007)
```

## ORG-AC-032 — Quản trị tenant mở khoá Org trong nhánh mình

- FR: `ORG-FR-004` · BR: `ORG-BR-001`, `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập, Org "Cửa hàng 1" thuộc tenant A, đang khoá ghi
When mở khoá Org "Cửa hàng 1"
Then Org trở về không khoá (trừ khi tenant A vẫn khoá — mức thật theo ORG-AC-018)
```

## ORG-AC-033 — Quản trị tenant khoá/mở khoá Org ngoài nhánh → từ chối

- FR: `ORG-FR-003`, `ORG-FR-004` · BR: `ORG-BR-009`

```gherkin
Given quản trị tenant A đăng nhập, Org "Kho" thuộc tenant B (ngoài nhánh A)
When cố khoá hoặc mở khoá Org "Kho"
Then hệ thống từ chối — Org ngoài nhánh tenant đang làm việc
```

### Việc còn mở

- Code site Tenant (`AppOrgController`) hiện chưa có SetLock — doc-debt #6.
