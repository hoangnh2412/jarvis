---
kind: AC
module: OST
feature: ost-unit-crud
---

# Quản lý đơn vị tổ chức — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

## Tạo đơn vị

### OST-AC-001 — Tạo đơn vị gốc

- FR: `OST-FR-001` · BR: `OST-BR-001`, `OST-BR-002`

```gherkin
Given quản trị Org "Công ty A" đang mở cơ cấu tổ chức
When tạo đơn vị mới mã "BGD", tên "Ban Giám đốc", loại "Ban", không chọn cha
Then hệ thống tạo đơn vị "BGD" thành công, là đơn vị gốc
And đơn vị ở trạng thái hoạt động
```

### OST-AC-002 — Tạo đơn vị con

- FR: `OST-FR-001` · BR: `OST-BR-003`

```gherkin
Given đơn vị "Ban Giám đốc" (BGD) đã tồn tại, đang hoạt động
When tạo đơn vị mã "PKT", tên "Phòng Kế toán", loại "Phòng", cha = BGD
Then hệ thống tạo đơn vị "PKT" thành công, cha là "BGD"
```

### OST-AC-003 — Mã trùng → từ chối

- FR: `OST-FR-001` · BR: `OST-BR-002`

```gherkin
Given Org đã có đơn vị mã "PKT"
When tạo đơn vị mới với mã "PKT"
Then hệ thống từ chối, báo mã đã tồn tại
```

### OST-AC-004 — Pháp nhân vô hiệu → từ chối

- FR: `OST-FR-001` · BR: `OST-BR-004`

```gherkin
Given pháp nhân "PL-001" đã vô hiệu
When tạo đơn vị mới và chọn pháp nhân "PL-001"
Then hệ thống từ chối — pháp nhân phải đang hoạt động
```

## Sửa đơn vị

### OST-AC-005 — Sửa tên, loại, pháp nhân

- FR: `OST-FR-002` · BR: `OST-BR-002`, `OST-BR-004`

```gherkin
Given đơn vị "Phòng Kế toán" (PKT) đã tồn tại
When sửa tên thành "Phòng Tài chính – Kế toán", đổi loại thành "Ban"
Then hệ thống cập nhật thành công
```

### OST-AC-006 — Mã mới trùng → từ chối

- FR: `OST-FR-002` · BR: `OST-BR-002`

```gherkin
Given Org có đơn vị "PKT" và "PNS"
When sửa mã "PKT" thành "PNS"
Then hệ thống từ chối — mã đã tồn tại
```

## Di chuyển đơn vị

### OST-AC-007 — Di chuyển sang cha mới

- FR: `OST-FR-003` · BR: `OST-BR-005`

```gherkin
Given cây: BGD → PKT, và đơn vị "Khối Tài chính" (KTC) đang hoạt động
When di chuyển PKT từ dưới BGD sang dưới KTC
Then PKT trở thành con của KTC
And con cháu của PKT di chuyển theo
```

### OST-AC-008 — Di chuyển thành con cháu chính nó → từ chối

- FR: `OST-FR-003` · BR: `OST-BR-005`

```gherkin
Given cây: BGD → KTC → PKT
When di chuyển BGD sang dưới PKT
Then hệ thống từ chối — tạo vòng trong cây
```

### OST-AC-009 — Cha mới vô hiệu → từ chối

- FR: `OST-FR-003` · BR: `OST-BR-005`

```gherkin
Given đơn vị KTC đã vô hiệu
When di chuyển PKT sang dưới KTC
Then hệ thống từ chối — cha mới phải đang hoạt động
```
