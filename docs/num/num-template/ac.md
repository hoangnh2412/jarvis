---
kind: AC
module: NUM
feature: num-template
version: "—"
status: Draft
traces:
  satisfies:
    - NUM-FR-001
    - NUM-FR-002
    - NUM-FR-003
    - NUM-FR-004
    - NUM-FR-005
    - NUM-FR-006
    - NUM-FR-007
---

# Acceptance Criteria — num-template (Quản lý mẫu số)

## 1. Mục đích

Tiêu chí chấp nhận cho các FR trong [num-template/fr.md](fr.md).

## 2. Danh mục tiêu chí

| AC ID | FR ID | Mô tả ngắn | Priority |
|-------|-------|------------|----------|
| NUM-AC-001 | NUM-FR-001 | Tạo mẫu thành công | Must |
| NUM-AC-002 | NUM-FR-001 | Khoá trùng bị từ chối | Must |
| NUM-AC-003 | NUM-FR-002 | Xem danh sách phân trang | Must |
| NUM-AC-004 | NUM-FR-003 | Xem chi tiết mẫu + chuỗi | Must |
| NUM-AC-005 | NUM-FR-004 | Sửa format không ảnh hưởng số cũ | Must |
| NUM-AC-006 | NUM-FR-004 | Không cho sửa khoá | Must |
| NUM-AC-007 | NUM-FR-005 | Vô hiệu hoá yêu cầu xác nhận | Must |
| NUM-AC-008 | NUM-FR-005 | Mẫu vô hiệu hoá không cấp số | Must |
| NUM-AC-009 | NUM-FR-006 | Xem chuỗi theo chu kỳ và đơn vị | Must |
| NUM-AC-010 | NUM-FR-007 | Set counter ≥ hiện tại | Must |
| NUM-AC-011 | NUM-FR-007 | Set counter < hiện tại cần xác nhận | Must |

## 3. Kịch bản Gherkin

### NUM-AC-001 — Tạo mẫu thành công `[OK]`

```gherkin
Scenario: Tạo mẫu số mới
  Given Admin đang ở tổ chức "Công ty A"
    And chưa có mẫu số nào có khoá "INVOICE"
  When Admin tạo mẫu với khoá "INVOICE", format "HD-{YYYY}-{SEQ:5}", reset theo năm
  Then hệ thống lưu mẫu thành công
    And mẫu hiện trong danh sách với trạng thái "hoạt động"
```

### NUM-AC-002 — Khoá trùng bị từ chối `[OK]`

```gherkin
Scenario: Tạo mẫu trùng khoá
  Given tổ chức "Công ty A" đã có mẫu khoá "INVOICE"
  When Admin tạo mẫu mới với khoá "INVOICE"
  Then hệ thống báo lỗi "Khoá đã tồn tại"
    And không tạo mẫu mới
```

### NUM-AC-003 — Xem danh sách phân trang `[OK]`

```gherkin
Scenario: Xem danh sách mẫu số
  Given tổ chức có 25 mẫu số
  When Admin mở danh sách mẫu số, trang 1, kích thước 10
  Then hiển thị 10 mẫu đầu tiên
    And mỗi dòng có: khoá, format, chu kỳ, trạng thái
    And có phân trang (3 trang)
```

### NUM-AC-004 — Xem chi tiết mẫu kèm chuỗi `[OK]`

```gherkin
Scenario: Xem chi tiết mẫu số
  Given mẫu "INVOICE" đã cấp số cho chi nhánh HN (counter = 42) và SG (counter = 18)
  When Admin mở chi tiết mẫu "INVOICE"
  Then hiển thị thông tin mẫu (format, chu kỳ, bước nhảy, lịch sử bật/tắt)
    And bảng chuỗi có 2 dòng: HN (counter 42) và SG (counter 18) kèm lần cấp cuối
```

### NUM-AC-005 — Sửa format không ảnh hưởng số cũ `[OK]`

```gherkin
Scenario: Sửa format mẫu
  Given mẫu "INVOICE" format "HD-{YYYY}-{SEQ:5}" đã cấp số "HD-2026-00042"
  When Admin sửa format thành "INV-{YYYY}-{SEQ:4}"
  Then mẫu cập nhật thành công
    And số "HD-2026-00042" đã cấp trước đó không bị thay đổi
    And lần cấp số tiếp theo trả "INV-2026-0043"
```

### NUM-AC-006 — Không cho sửa khoá `[OK]`

```gherkin
Scenario: Sửa khoá bị chặn
  Given mẫu "INVOICE" đã tồn tại
  When Admin cố sửa khoá thành "INV"
  Then hệ thống không cho sửa khoá
    And hiển thị khoá ở trạng thái chỉ đọc
```

### NUM-AC-007 — Vô hiệu hoá yêu cầu xác nhận `[OK]`

```gherkin
Scenario: Vô hiệu hoá mẫu số
  Given mẫu "INVOICE" đang hoạt động
  When Admin chọn "Vô hiệu hoá"
  Then hệ thống yêu cầu xác nhận
  When Admin xác nhận
  Then mẫu chuyển trạng thái "vô hiệu hoá"
    And dữ liệu chuỗi và lịch sử vẫn còn
```

### NUM-AC-008 — Mẫu vô hiệu hoá không cấp số `[OK]`

```gherkin
Scenario: Cấp số từ mẫu đã vô hiệu hoá
  Given mẫu "INVOICE" đã vô hiệu hoá
  When phần mềm gọi cấp số với khoá "INVOICE"
  Then hệ thống báo lỗi "Mẫu số không hợp lệ"
    And không cấp số
```

### NUM-AC-009 — Xem chuỗi theo chu kỳ và đơn vị `[OK]`

```gherkin
Scenario: Xem chuỗi khi có nhiều chu kỳ
  Given mẫu "INVOICE" reset theo tháng
    And đã cấp số tháng 11/2026 (counter 55) và tháng 12/2026 (counter 12) cho chi nhánh HN
  When Admin xem chi tiết mẫu "INVOICE"
  Then bảng chuỗi có 2 dòng:
    | Chu kỳ   | Đơn vị | Counter | Lần cấp cuối |
    | 2026-12  | HN     | 12      | ...          |
    | 2026-11  | HN     | 55      | ...          |
```

### NUM-AC-010 — Set counter giá trị hợp lệ `[OK]`

```gherkin
Scenario: Đặt lại counter với giá trị lớn hơn
  Given chuỗi "INVOICE" / HN / 2026 có counter = 42
  When Admin đặt counter = 500
  Then hệ thống chấp nhận
    And counter cập nhật thành 500
    And lần cấp số tiếp theo trả 501
```

### NUM-AC-011 — Set counter giá trị nhỏ hơn cần xác nhận `[OK]`

```gherkin
Scenario: Đặt lại counter nhỏ hơn hiện tại
  Given chuỗi "INVOICE" / HN / 2026 có counter = 42
  When Admin đặt counter = 10
  Then hệ thống cảnh báo "Giá trị nhỏ hơn vị trí hiện tại, có thể trùng số"
    And yêu cầu xác nhận
  When Admin xác nhận
  Then counter cập nhật thành 10
```
