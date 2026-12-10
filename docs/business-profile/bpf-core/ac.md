---
kind: AC
module: BPF
feature: bpf-core
---

# Acceptance Criteria — bpf-core

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

## Tổng hợp

| AC | Tên ngắn | FR | BR | Loại | Tag |
|----|----------|----|----|------|-----|
| `BPF-AC-001` | Xem hồ sơ đã có | FR-001 | BR-001 | Happy | `[REVIEW]` |
| `BPF-AC-002` | Xem hồ sơ chưa có → trang rỗng | FR-001 | BR-001 | Edge | `[REVIEW]` |
| `BPF-AC-003` | Cập nhật — lần đầu tạo luôn | FR-002 | BR-001 | Happy | `[REVIEW]` |
| `BPF-AC-004` | Cập nhật hồ sơ đã có | FR-002 | BR-001 | Happy | `[REVIEW]` |
| `BPF-AC-005` | Entity khoá ghi → chỉ xem | FR-002 | BR-002 | Negative | `[REVIEW]` |
| `BPF-AC-006` | MST trống → báo lỗi | FR-002, FR-003 | BR-001 | Validation | `[REVIEW]` |
| `BPF-AC-007` | Trường vượt giới hạn → báo lỗi | FR-002, FR-003 | BR-001 | Validation | `[REVIEW]` |
| `BPF-AC-008` | Tạo hồ sơ pháp nhân | FR-003 | BR-001, BR-003 | Happy | `[REVIEW]` |
| `BPF-AC-009` | Đơn vị thừa kế hồ sơ từ cha | FR-001 | BR-001, BR-003 | Happy | `[REVIEW]` |
| `BPF-AC-010` | Không có quyền sửa → báo lỗi | FR-002, FR-003 | — | Negative | `[REVIEW]` |
| `BPF-AC-011` | MST trùng trong Org → báo lỗi | FR-002, FR-003 | BR-006 | Validation | `[REVIEW]` |

---

## BPF-AC-001 — Xem hồ sơ đã có

- FR: `BPF-FR-001` · BR: `BPF-BR-001`

```gherkin
Given Org "Cửa hàng 1" đã có hồ sơ doanh nghiệp (MST, địa chỉ, ngân hàng, người đại diện)
When người dùng mở hồ sơ Org
Then thấy đầy đủ 18 trường: MST, địa chỉ, điện thoại, email, ngân hàng, người đại diện…
```

## BPF-AC-002 — Xem hồ sơ chưa có → trang rỗng

- FR: `BPF-FR-001` · BR: `BPF-BR-001`

```gherkin
Given Org "Cửa hàng 2" chưa có hồ sơ
When người dùng mở hồ sơ
Then hiển thị trang rỗng, các trường trống, không báo lỗi
```

## BPF-AC-003 — Cập nhật — lần đầu tạo luôn

- FR: `BPF-FR-002` · BR: `BPF-BR-001`

```gherkin
Given Org "Cửa hàng 2" chưa có hồ sơ
  And người dùng có quyền sửa hồ sơ
When người dùng nhập MST "0309876543", địa chỉ, ngân hàng và lưu
Then hồ sơ được tạo với thông tin vừa nhập
```

## BPF-AC-004 — Cập nhật hồ sơ đã có

- FR: `BPF-FR-002` · BR: `BPF-BR-001`

```gherkin
Given Org "Cửa hàng 1" đã có hồ sơ
  And người dùng có quyền sửa hồ sơ
When người dùng sửa địa chỉ từ "123 Lê Lợi" thành "456 Nguyễn Huệ" và lưu
Then hồ sơ cập nhật địa chỉ mới
```

## BPF-AC-005 — Entity khoá ghi → chỉ xem

- FR: `BPF-FR-002` · BR: `BPF-BR-002`

```gherkin
Given Org "Cửa hàng 1" đang khoá ghi
When người dùng mở hồ sơ
Then chỉ xem được, không sửa được
```

## BPF-AC-006 — MST trống → báo lỗi

- FR: `BPF-FR-002`, `BPF-FR-003` · BR: `BPF-BR-001`

```gherkin
Given người dùng sửa (hoặc tạo) hồ sơ doanh nghiệp
When để trống MST và lưu
Then báo lỗi "MST bắt buộc", không lưu
```

## BPF-AC-007 — Trường vượt giới hạn → báo lỗi

- FR: `BPF-FR-002`, `BPF-FR-003` · BR: `BPF-BR-001`

```gherkin
Given người dùng sửa hồ sơ
When nhập Địa chỉ dài hơn 1000 ký tự
Then báo lỗi vượt giới hạn, không lưu
```

## BPF-AC-008 — Tạo hồ sơ pháp nhân

- FR: `BPF-FR-003` · BR: `BPF-BR-001`, `BPF-BR-003`

```gherkin
Given Org "Tập đoàn ABC" đang hoạt động
  And người quản lý có quyền quản lý hồ sơ
When tạo hồ sơ doanh nghiệp mới: MST "0123456789-001", tên "Chi nhánh Hà Nội", địa chỉ "1 Hoàng Hoa Thám, HN"
Then hồ sơ được tạo, sẵn sàng gắn vào đơn vị trong cơ cấu tổ chức
```

## BPF-AC-009 — Đơn vị thừa kế hồ sơ từ cha

- FR: `BPF-FR-001` · BR: `BPF-BR-001`, `BPF-BR-003`

```gherkin
Given đơn vị "Chi nhánh HN" gắn hồ sơ "Chi nhánh ABC HN"
  And đơn vị "Phòng KD HN" là con của "Chi nhánh HN", không gắn hồ sơ riêng
When người dùng mở hồ sơ pháp nhân của "Phòng KD HN"
Then hiển thị hồ sơ "Chi nhánh ABC HN" (thừa kế từ cha)
```

## BPF-AC-010 — Không có quyền sửa → báo lỗi

- FR: `BPF-FR-002`, `BPF-FR-003`

```gherkin
Given người dùng không có quyền sửa hồ sơ doanh nghiệp
When người dùng cố sửa hồ sơ
Then báo lỗi không có quyền, không lưu được
```

## BPF-AC-011 — MST trùng trong Org → báo lỗi

- FR: `BPF-FR-002`, `BPF-FR-003` · BR: `BPF-BR-006`

```gherkin
Given Org "Tập đoàn ABC" đã có hồ sơ chính MST "0123456789"
When người quản lý tạo pháp nhân mới với MST "0123456789"
Then báo lỗi "MST đã tồn tại trong Org", không tạo được
```
