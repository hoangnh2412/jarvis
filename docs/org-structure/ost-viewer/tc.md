---
kind: TC
module: OST
feature: ost-viewer
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-035
    - OST-AC-036
---

# Xem cây cơ cấu và thành viên — Test Cases

### OST-TC-041 — Xem cây đơn vị

- **Trace:** `OST-AC-035`
- **Precondition:** Org "Công ty A" có cây: BGD → PKT, PNS.

```gherkin
Given Org "Công ty A" có cây: BGD (gốc) → PKT, PNS
When mở trang cơ cấu tổ chức (GET /units)
Then hiển thị cây đơn vị: Ban Giám đốc ở gốc, bên dưới là Phòng Kế toán và Phòng Nhân sự
And mỗi đơn vị hiện tên, mã, loại, trạng thái (hoạt động / vô hiệu)
```

### OST-TC-042 — Xem cây khi Org chưa có đơn vị

- **Trace:** `OST-AC-035` (edge case)
- **Precondition:** Org mới, chưa tạo đơn vị.

```gherkin
Given Org mới chưa có đơn vị nào
When mở trang cơ cấu tổ chức
Then hiển thị trạng thái rỗng
And hiện nút "Thêm đơn vị gốc" và "Tạo từ mẫu"
```

### OST-TC-043 — Tìm kiếm trên cây

- **Trace:** `OST-AC-035` (search)
- **Precondition:** Cây có nhiều đơn vị.

```gherkin
Given cây có các đơn vị: BGD, PKT, PNS, KTC, PBH
When nhập từ khoá "Kế toán" vào ô tìm kiếm
Then chỉ hiển thị Phòng Kế toán và tổ tiên của nó (BGD)
And các đơn vị không liên quan bị ẩn
```

### OST-TC-044 — Xem số thành viên theo đơn vị

- **Trace:** `OST-AC-035`, `OST-AC-036`
- **Precondition:** Phòng Kế toán có 3 thành viên hoạt động, 1 vô hiệu.

```gherkin
Given Phòng Kế toán có 3 thành viên hoạt động và 1 vô hiệu
When mở trang cơ cấu tổ chức
Then Phòng Kế toán hiển thị số thành viên: 3 hoạt động / 4 tổng
```

### OST-TC-045 — Xem danh sách thành viên theo đơn vị

- **Trace:** `OST-AC-036`
- **Precondition:** Phòng Kế toán có 3 thành viên hoạt động.

```gherkin
Given Phòng Kế toán có 3 thành viên hoạt động
When chọn Phòng Kế toán và mở danh sách thành viên
Then hiển thị danh sách 3 thành viên
And mỗi thành viên hiện: tên, chức vụ, ngạch, chức danh (nếu có)
```

### OST-TC-046 — Xem cây con (descendants)

- **Trace:** `OST-AC-035`
- **Precondition:** Cây: BGD → KTC → PKT, PNS.

```gherkin
Given cây: BGD → KTC → PKT, PNS
When gọi API lấy cây con của BGD (GET /units/{bgdId}/descendants)
Then trả về KTC, PKT, PNS (tất cả con cháu)
And không trả về BGD (chỉ con cháu)
```
