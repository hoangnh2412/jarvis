---
kind: AC
module: OST
feature: ost-positions
---

# Quản lý vị trí trên sơ đồ — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

### OST-AC-027 — Tạo vị trí trong đơn vị hoạt động

- FR: `OST-FR-008` · BR: `OST-BR-014`

```gherkin
Given đơn vị "Phòng Kế toán" đang hoạt động
When tạo vị trí mới trong Phòng Kế toán, gắn chức danh "Kế toán viên"
Then vị trí được tạo thành công, trạng thái hoạt động
```

### OST-AC-028 — Tạo vị trí trong đơn vị vô hiệu → từ chối

- FR: `OST-FR-008` · BR: `OST-BR-014`

```gherkin
Given đơn vị "Phòng Nhân sự" đã vô hiệu
When tạo vị trí mới trong Phòng Nhân sự
Then hệ thống từ chối — đơn vị phải đang hoạt động
```

### OST-AC-029 — Vị trí báo cáo chính nó → từ chối

- FR: `OST-FR-008` · BR: `OST-BR-015`

```gherkin
Given vị trí V1 đã tồn tại trong Phòng Kế toán
When sửa vị trí V1 để báo cáo cho chính V1
Then hệ thống từ chối — không được báo cáo cho chính mình
```
