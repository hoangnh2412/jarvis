---
kind: AC
module: NUM
feature: num-generate
version: "—"
status: Draft
traces:
  satisfies:
    - NUM-FR-101
    - NUM-FR-102
    - NUM-FR-103
    - NUM-FR-104
    - NUM-FR-105
---

# Acceptance Criteria — num-generate (Cấp số tuần tự)

## 1. Mục đích

Tiêu chí chấp nhận cho các FR trong [num-generate/fr.md](fr.md).

## 2. Danh mục tiêu chí

| AC ID | FR ID | Mô tả ngắn | Priority |
|-------|-------|------------|----------|
| NUM-AC-101 | NUM-FR-101 | Cấp số lần đầu | Must |
| NUM-AC-102 | NUM-FR-101 | Cấp số lần tiếp theo | Must |
| NUM-AC-103 | NUM-FR-101 | Mẫu không tồn tại bị từ chối | Must |
| NUM-AC-104 | NUM-FR-101 | Hai request đồng thời không trùng số | Must |
| NUM-AC-105 | NUM-FR-102 | Format placeholder mặc định | Must |
| NUM-AC-106 | NUM-FR-102 | Format placeholder tuỳ biến từ context | Must |
| NUM-AC-107 | NUM-FR-102 | Thiếu giá trị placeholder báo lỗi | Must |
| NUM-AC-108 | NUM-FR-102 | SEQ đệm số 0 | Must |
| NUM-AC-109 | NUM-FR-103 | Hai đơn vị có counter riêng | Must |
| NUM-AC-110 | NUM-FR-103 | Không truyền đơn vị dùng dãy chung | Must |
| NUM-AC-111 | NUM-FR-104 | Sang chu kỳ mới counter reset | Must |
| NUM-AC-112 | NUM-FR-104 | Không cấu hình reset dãy liên tục | Must |
| NUM-AC-113 | NUM-FR-105 | Guard pass cho cấp số | Must |
| NUM-AC-114 | NUM-FR-105 | Guard fail từ chối cấp số | Must |
| NUM-AC-115 | NUM-FR-105 | Không có hook cấp số bình thường | Must |

## 3. Kịch bản Gherkin

### NUM-AC-101 — Cấp số lần đầu `[OK]`

```gherkin
Scenario: Cấp số lần đầu cho mẫu mới
  Given mẫu "INVOICE" format "HD-{YYYY}-{SEQ:5}" reset theo năm, bước nhảy 1
    And chưa có chuỗi nào cho năm 2026
  When phần mềm gọi cấp số với khoá "INVOICE"
  Then trả về chuỗi "HD-2026-00001" với counter = 1
```

### NUM-AC-102 — Cấp số lần tiếp theo `[OK]`

```gherkin
Scenario: Cấp số tiếp theo
  Given chuỗi "INVOICE" năm 2026 có counter = 42
  When phần mềm gọi cấp số với khoá "INVOICE"
  Then trả về chuỗi "HD-2026-00043" với counter = 43
```

### NUM-AC-103 — Mẫu không tồn tại `[OK]`

```gherkin
Scenario: Cấp số từ mẫu không tồn tại
  Given tổ chức không có mẫu khoá "UNKNOWN"
  When phần mềm gọi cấp số với khoá "UNKNOWN"
  Then hệ thống báo lỗi "Mẫu số không hợp lệ"
    And không cấp số
```

### NUM-AC-104 — Hai request đồng thời không trùng `[OK]`

```gherkin
Scenario: Hai request đồng thời cùng chuỗi
  Given chuỗi "INVOICE" năm 2026 có counter = 42
  When hai phần mềm gọi cấp số cùng lúc với khoá "INVOICE"
  Then một request nhận counter 43, request còn lại nhận counter 44
    And không có hai request nhận cùng counter
```

### NUM-AC-105 — Format placeholder mặc định `[OK]`

```gherkin
Scenario: Format có placeholder ngày tháng
  Given mẫu "RECEIPT" format "RC-{YYYY}{MM}{DD}-{SEQ:3}"
    And ngày hiện tại là 05/12/2026
  When phần mềm gọi cấp số
  Then trả về "RC-20261205-001"
```

### NUM-AC-106 — Format placeholder tuỳ biến `[OK]`

```gherkin
Scenario: Format có placeholder do phần mềm truyền
  Given mẫu "INVOICE" format "{BRANCH}-{YYYY}-{SEQ:5}"
  When phần mềm gọi cấp số truyền BRANCH = "HN"
  Then trả về "HN-2026-00001"
```

### NUM-AC-107 — Thiếu giá trị placeholder `[OK]`

```gherkin
Scenario: Format có placeholder mà phần mềm không truyền
  Given mẫu "INVOICE" format "{BRANCH}-{YYYY}-{SEQ:5}"
  When phần mềm gọi cấp số không truyền BRANCH
  Then hệ thống báo lỗi "Thiếu giá trị cho placeholder BRANCH"
    And không cấp số
```

### NUM-AC-108 — SEQ đệm số 0 `[OK]`

```gherkin
Scenario: SEQ đệm đủ chữ số
  Given mẫu format "INV-{SEQ:5}", counter hiện tại = 41
  When phần mềm gọi cấp số
  Then trả về "INV-00042"
```

### NUM-AC-109 — Hai đơn vị có counter riêng `[OK]`

```gherkin
Scenario: Tách dãy theo đơn vị
  Given mẫu "INVOICE" format "{UNIT}-{SEQ:5}"
  When phần mềm cấp số cho đơn vị "HN" 3 lần
    And phần mềm cấp số cho đơn vị "SG" 2 lần
  Then dãy HN có counter = 3
    And dãy SG có counter = 2
    And số cuối HN là "HN-00003", số cuối SG là "SG-00002"
```

### NUM-AC-110 — Không truyền đơn vị dùng dãy chung `[OK]`

```gherkin
Scenario: Không tách dãy
  Given mẫu "EMP" format "NV-{SEQ:4}"
  When phần mềm cấp số 3 lần không truyền đơn vị
  Then trả về "NV-0001", "NV-0002", "NV-0003" — cùng một dãy
```

### NUM-AC-111 — Sang chu kỳ mới counter reset `[OK]`

```gherkin
Scenario: Reset counter khi sang năm mới
  Given mẫu "INVOICE" format "HD-{YYYY}-{SEQ:5}" reset theo năm
    And chuỗi năm 2026 có counter = 99
  When sang năm 2027, phần mềm gọi cấp số
  Then trả về "HD-2027-00001" với counter = 1
    And chuỗi năm 2026 vẫn giữ counter = 99
```

### NUM-AC-112 — Không reset dãy liên tục `[OK]`

```gherkin
Scenario: Mẫu không reset
  Given mẫu "EMP" format "NV-{SEQ:4}" không cấu hình reset
    And counter hiện tại = 500
  When sang năm mới, phần mềm gọi cấp số
  Then trả về "NV-0501" — counter tiếp tục, không reset
```

### NUM-AC-113 — Guard pass `[OK]`

```gherkin
Scenario: Hook guard cho phép cấp số
  Given mẫu "INVOICE" có hook yêu cầu ngày hoá đơn tăng dần
    And ngày hoá đơn cuối trên chuỗi là 03/12/2026
  When phần mềm gọi cấp số truyền invoiceDate = "05/12/2026"
  Then hệ thống cấp số thành công
    And ngày hoá đơn cuối trên chuỗi cập nhật thành 05/12/2026
```

### NUM-AC-114 — Guard fail `[OK]`

```gherkin
Scenario: Hook guard từ chối cấp số
  Given mẫu "INVOICE" có hook yêu cầu ngày hoá đơn tăng dần
    And ngày hoá đơn cuối trên chuỗi là 05/12/2026
  When phần mềm gọi cấp số truyền invoiceDate = "03/12/2026"
  Then hệ thống từ chối cấp số
    And báo lỗi "Ngày hoá đơn phải sau 05/12/2026"
    And counter không thay đổi
```

### NUM-AC-115 — Không có hook cấp số bình thường `[OK]`

```gherkin
Scenario: Mẫu không có hook
  Given mẫu "EMP" không đăng ký hook
  When phần mềm gọi cấp số
  Then hệ thống cấp số bình thường
    And không kiểm tra điều kiện gì thêm
```
