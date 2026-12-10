---
kind: AC
module: ORG
feature: org-profile
---

# Acceptance Criteria — org-profile

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `ORG-AC-023` | Xem hồ sơ tổ chức | FR-006 | BR-008 | Happy | `[REVIEW]` |
| `ORG-AC-024` | Cập nhật hồ sơ — lần đầu tạo luôn | FR-007 | BR-008 | Happy | `[REVIEW]` |
| `ORG-AC-025` | Cập nhật hồ sơ Org khoá ghi → chỉ xem | FR-007 | BR-001 | Negative | `[REVIEW]` |

## ORG-AC-023 — Xem hồ sơ tổ chức

- FR: `ORG-FR-006` · BR: `ORG-BR-008`

```gherkin
Given Org "Cửa hàng 1" đã có hồ sơ (địa chỉ, ngân hàng, người đại diện)
When người dùng mở hồ sơ Org
Then thấy đầy đủ thông tin: địa chỉ, điện thoại, email, ngân hàng, người đại diện…
```

## ORG-AC-024 — Cập nhật hồ sơ — lần đầu tạo luôn

- FR: `ORG-FR-007` · BR: `ORG-BR-008`

```gherkin
Given Org "Cửa hàng 1" chưa có hồ sơ
When người dùng nhập địa chỉ, ngân hàng và lưu
Then hồ sơ được tạo với thông tin vừa nhập
```

## ORG-AC-025 — Cập nhật hồ sơ Org khoá ghi → chỉ xem

- FR: `ORG-FR-007` · BR: `ORG-BR-001`

```gherkin
Given Org "Cửa hàng 1" đang khoá ghi
When người dùng mở hồ sơ
Then chỉ xem được, không sửa được
```
