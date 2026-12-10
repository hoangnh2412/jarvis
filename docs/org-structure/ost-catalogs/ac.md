---
kind: AC
module: OST
feature: ost-catalogs
---

# Danh mục hỗ trợ — Acceptance Criteria

> CRUD danh mục (nhóm, mục, override) do module **CAT** quản lý — xem [AC cat-management](../../catalog/cat-management/ac.md). Feature này chỉ ghi AC riêng OST (satellite).

## Quản lý biểu tượng loại đơn vị

### OST-AC-021 — Gắn biểu tượng loại đơn vị

- FR: `OST-FR-006` · BR: `OST-BR-009`, `CAT-BR-031`

```gherkin
Given loại đơn vị "Trung tâm" tồn tại trong CAT (group UNIT_TYPE)
When quản trị Org gắn biểu tượng "building" cho "Trung tâm"
Then bảng satellite OST lưu (CatalogItemId, icon="building")
And cây đơn vị hiển thị biểu tượng "building" cho đơn vị loại "Trung tâm"
```

### OST-AC-022 — Sửa biểu tượng loại đơn vị

- FR: `OST-FR-006` · BR: `OST-BR-009`

```gherkin
Given loại đơn vị "Trung tâm" đã có biểu tượng "building"
When sửa biểu tượng thành "landmark"
Then hệ thống cập nhật satellite thành công
And cây đơn vị hiển thị biểu tượng "landmark"
```

### OST-AC-023 — Biểu tượng ngoài danh sách → mặc định

- FR: `OST-FR-006` · BR: `OST-BR-009`

```gherkin
Given danh sách biểu tượng cho phép: building, landmark, users, circle, ...
When quản trị gắn biểu tượng "custom-icon" (ngoài danh sách)
Then hệ thống đưa về biểu tượng mặc định "circle"
```

## ~~Quản lý chức danh~~ → deprecated

> OST-AC-024, OST-AC-025, OST-AC-026 **deprecated** — chức danh chuyển hoàn toàn sang module CAT. Xem [AC cat-management](../../catalog/cat-management/ac.md). DEC-REQ-009.
