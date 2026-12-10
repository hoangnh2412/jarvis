---
kind: TC
module: OST
feature: ost-catalogs
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-021
    - OST-AC-022
    - OST-AC-023
---

# Danh mục hỗ trợ — Test Cases

> CRUD danh mục → TC ở module CAT. Feature này chỉ ghi TC cho satellite loại đơn vị (biểu tượng, màu).

## FR-006 — Quản lý biểu tượng loại đơn vị

### OST-TC-019 — Gắn biểu tượng loại đơn vị mới

- **Trace:** `OST-AC-021`
- **Precondition:** Loại đơn vị "Trung tâm" tồn tại trong CAT (group UNIT_TYPE). Chưa có satellite.

```gherkin
Given loại đơn vị "Trung tâm" tồn tại trong CAT
And chưa có biểu tượng riêng
When quản trị Org gắn biểu tượng "building"
Then bảng satellite lưu icon="building"
And cây đơn vị hiển thị biểu tượng "building"
```

### OST-TC-020 — Sửa biểu tượng

- **Trace:** `OST-AC-022`
- **Precondition:** Loại "Trung tâm" đã có biểu tượng "building".

```gherkin
Given loại "Trung tâm" có biểu tượng "building"
When sửa biểu tượng thành "landmark"
Then satellite cập nhật icon="landmark"
```

### OST-TC-021 — Biểu tượng ngoài danh sách → mặc định circle

- **Trace:** `OST-AC-023`
- **Precondition:** Danh sách cho phép: building, landmark, users, circle, ...

```gherkin
Given danh sách biểu tượng cho phép không có "custom-icon"
When gắn biểu tượng "custom-icon"
Then hệ thống đưa về "circle"
```

### OST-TC-022 — Loại đơn vị chưa có satellite → hiển thị mặc định

- **Trace:** `OST-AC-021` (edge)
- **Precondition:** Loại "Phòng" tồn tại trong CAT, chưa ai gắn biểu tượng.

```gherkin
Given loại "Phòng" chưa có satellite
When hiển thị cây đơn vị có đơn vị loại "Phòng"
Then hiển thị biểu tượng mặc định "circle"
```

## ~~Chức danh~~ → deprecated

> OST-TC-025, OST-TC-026, OST-TC-027 **deprecated** — TC chức danh chuyển sang module CAT (CAT-TC-001…044). DEC-REQ-009.
