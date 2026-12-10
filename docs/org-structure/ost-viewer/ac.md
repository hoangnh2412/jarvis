---
kind: AC
module: OST
feature: ost-viewer
---

# Xem cây cơ cấu và thành viên — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

### OST-AC-035 — Xem cây đơn vị

- FR: `OST-FR-011` · BR: `OST-BR-001`

```gherkin
Given Org "Công ty A" có cây: BGD → PKT, PNS
When mở trang cơ cấu tổ chức
Then hiển thị cây đơn vị: Ban Giám đốc, bên dưới là Phòng Kế toán và Phòng Nhân sự
And mỗi đơn vị hiện tên, loại, trạng thái, số thành viên
```

### OST-AC-036 — Xem thành viên theo đơn vị

- FR: `OST-FR-011` · BR: `OST-BR-001`

```gherkin
Given Phòng Kế toán có 3 thành viên hoạt động
When chọn Phòng Kế toán trên cây
Then hiển thị danh sách 3 thành viên kèm chức vụ, ngạch, chức danh
```
