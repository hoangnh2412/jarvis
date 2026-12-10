---
kind: AC
module: OST
feature: ost-template
---

# Áp mẫu cơ cấu — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

### OST-AC-033 — Xem trước mẫu cơ cấu

- FR: `OST-FR-010` · BR: `OST-BR-017`

```gherkin
Given quản trị chọn mẫu "Công ty sản xuất", đặt tên gốc "Công ty B"
When bấm xem trước
Then hệ thống hiển thị danh sách đơn vị sẽ tạo (tên, loại, quan hệ cha-con)
And chưa tạo gì vào cơ cấu thật
```

### OST-AC-034 — Áp mẫu cơ cấu

- FR: `OST-FR-010` · BR: `OST-BR-017`

```gherkin
Given quản trị đã xem trước mẫu "Công ty sản xuất" cho Org "Công ty B"
When xác nhận áp mẫu
Then hệ thống tạo toàn bộ đơn vị theo mẫu vào cây cơ cấu Org
```
