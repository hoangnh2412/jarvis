---
kind: AC
module: NUM
feature: num-history
version: "—"
status: Draft
traces:
  satisfies:
    - NUM-FR-201
    - NUM-FR-202
    - NUM-FR-203
    - NUM-FR-204
---

# Acceptance Criteria — num-history (Lịch sử sinh số)

## 1. Mục đích

Tiêu chí chấp nhận cho các FR trong [num-history/fr.md](fr.md).

## 2. Danh mục tiêu chí

| AC ID | FR ID | Mô tả ngắn | Priority |
|-------|-------|------------|----------|
| NUM-AC-201 | NUM-FR-201 | Ghi lịch sử khi mẫu bật | Must |
| NUM-AC-202 | NUM-FR-201 | Không ghi khi mẫu tắt | Must |
| NUM-AC-203 | NUM-FR-201 | Context đầy đủ trong lịch sử | Must |
| NUM-AC-204 | NUM-FR-202 | Xem danh sách phân trang | Must |
| NUM-AC-205 | NUM-FR-202 | Lọc theo khoảng thời gian | Should |
| NUM-AC-206 | NUM-FR-203 | Tra cứu theo context field | Must |
| NUM-AC-207 | NUM-FR-203 | Tra cứu không trả bản ghi đã xoá | Must |
| NUM-AC-208 | NUM-FR-204 | Xoá mềm yêu cầu xác nhận | Must |
| NUM-AC-209 | NUM-FR-204 | Bản ghi xoá mềm vẫn tồn tại | Must |
| NUM-AC-210 | NUM-FR-204 | Không có xoá cứng | Must |

## 3. Kịch bản Gherkin

### NUM-AC-201 — Ghi lịch sử khi mẫu bật `[OK]`

```gherkin
Scenario: Ghi lịch sử tự động
  Given mẫu "INVOICE" bật lịch sử
  When phần mềm gọi cấp số truyền invoiceId = "X", createdBy = "user-A"
    And hệ thống cấp số 42, chuỗi "HD-2026-00042"
  Then bản ghi lịch sử được tạo với:
    | Counter | FormattedValue  | invoiceId | createdBy |
    | 42      | HD-2026-00042   | X         | user-A    |
    And thời điểm ghi là thời điểm cấp số
```

### NUM-AC-202 — Không ghi khi mẫu tắt `[OK]`

```gherkin
Scenario: Mẫu tắt lịch sử
  Given mẫu "EMP" tắt lịch sử
  When phần mềm gọi cấp số
  Then hệ thống cấp số thành công
    And không tạo bản ghi lịch sử nào
```

### NUM-AC-203 — Context đầy đủ `[OK]`

```gherkin
Scenario: Lưu toàn bộ context
  Given mẫu "INVOICE" bật lịch sử
  When phần mềm gọi cấp số truyền invoiceId = "X", invoiceDate = "2026-12-05", BRANCH = "HN"
  Then bản ghi lịch sử lưu tất cả: invoiceId, invoiceDate, BRANCH
    And không lọc bỏ thông tin nào
```

### NUM-AC-204 — Xem danh sách phân trang `[OK]`

```gherkin
Scenario: Xem danh sách lịch sử
  Given mẫu "INVOICE" có 50 bản ghi lịch sử
  When vận hành mở danh sách lịch sử mẫu "INVOICE", trang 1, kích thước 20
  Then hiển thị 20 bản ghi đầu tiên
    And mỗi dòng có: số, chuỗi format, thời điểm, trạng thái (còn / đã xoá)
    And có phân trang (3 trang)
```

### NUM-AC-205 — Lọc theo thời gian `[OK]`

```gherkin
Scenario: Lọc lịch sử theo khoảng ngày
  Given mẫu "INVOICE" có lịch sử từ 01/12 đến 05/12
  When vận hành lọc từ 03/12 đến 05/12
  Then chỉ hiển thị bản ghi trong khoảng 03/12 — 05/12
```

### NUM-AC-206 — Tra cứu theo context field `[OK]`

```gherkin
Scenario: Tìm số đã cấp cho hoá đơn X
  Given mẫu "INVOICE" bật lịch sử
    And số 42 đã cấp với invoiceId = "X"
    And số 43 đã cấp với invoiceId = "Y"
  When vận hành tra cứu: trường "invoiceId", giá trị "X"
  Then trả về đúng 1 bản ghi: counter 42, invoiceId "X"
    And không trả bản ghi counter 43
```

### NUM-AC-207 — Tra cứu không trả bản ghi đã xoá `[OK]`

```gherkin
Scenario: Bản ghi đã xoá mềm không hiện khi tra cứu
  Given số 42 đã cấp với invoiceId = "X"
    And bản ghi lịch sử của số 42 đã xoá mềm
  When vận hành tra cứu: trường "invoiceId", giá trị "X"
  Then không trả kết quả
```

### NUM-AC-208 — Xoá mềm yêu cầu xác nhận `[OK]`

```gherkin
Scenario: Xoá mềm bản ghi
  Given bản ghi lịch sử số 42 đang tồn tại
  When vận hành chọn "Xoá"
  Then hệ thống yêu cầu xác nhận
  When vận hành xác nhận
  Then bản ghi đánh dấu "đã xoá"
    And ghi thời điểm xoá
```

### NUM-AC-209 — Bản ghi xoá mềm vẫn tồn tại `[OK]`

```gherkin
Scenario: Bản ghi đã xoá vẫn hiện trong danh sách
  Given bản ghi lịch sử số 42 đã xoá mềm
  When vận hành xem danh sách lịch sử, lọc "tất cả"
  Then bản ghi số 42 hiện với trạng thái "đã xoá"
```

### NUM-AC-210 — Không có xoá cứng `[OK]`

```gherkin
Scenario: Không có nút xoá cứng
  Given bản ghi lịch sử số 42 đã xoá mềm
  Then không có thao tác nào xoá cứng bản ghi khỏi cơ sở dữ liệu
```
