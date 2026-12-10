---
kind: TC
module: OST
feature: ost-template
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-033
    - OST-AC-034
---

# Áp mẫu cơ cấu — Test Cases

### OST-TC-034 — Xem trước mẫu "Công ty đơn giản"

- **Trace:** `OST-AC-033`
- **Precondition:** Org tồn tại.

```gherkin
Given quản trị chọn mẫu "simple-company", đặt tên gốc "Công ty B"
When gọi API xem trước (GET /templates/simple-company/preview?rootName=Công ty B)
Then hệ thống trả danh sách đơn vị sẽ tạo (gốc + phòng ban)
And mỗi đơn vị có code, name, unitType, parentCode, path
And chưa ghi gì vào DB
```

### OST-TC-035 — Xem trước mẫu "Tổng công ty"

- **Trace:** `OST-AC-033`
- **Precondition:** Org tồn tại.

```gherkin
Given quản trị chọn mẫu "corporation", đặt tên gốc "Tập đoàn X"
When gọi API xem trước
Then hệ thống trả danh sách gồm gốc + các khối + phòng ban
And cây có ≥ 3 cấp
And chưa ghi gì vào DB
```

### OST-TC-036 — Xem trước mẫu với tên gốc không tạo được mã → lỗi

- **Trace:** `OST-AC-033` (negative)
- **Precondition:** Không có.

```gherkin
Given quản trị chọn mẫu bất kỳ, đặt tên gốc = chuỗi rỗng hoặc chỉ ký tự đặc biệt
When gọi API xem trước
Then hệ thống trả lỗi — tên gốc không tạo được mã
```

### OST-TC-037 — Áp mẫu thành công

- **Trace:** `OST-AC-034`
- **Precondition:** Org chưa có đơn vị nào. Đã xem trước mẫu và có confirmCode.

```gherkin
Given quản trị đã xem trước mẫu "simple-company" cho "Công ty B"
And Org chưa có đơn vị nào
When gửi yêu cầu áp mẫu với confirmCode đúng và danh sách rows khớp preview
Then hệ thống tạo toàn bộ đơn vị theo mẫu vào cây cơ cấu
And số đơn vị tạo = số rows trong preview
```

### OST-TC-038 — Áp mẫu khi Org đã có đơn vị → từ chối

- **Trace:** `OST-AC-034` (negative)
- **Precondition:** Org đã có ít nhất 1 đơn vị.

```gherkin
Given Org đã có đơn vị trong cây
When gửi yêu cầu áp mẫu
Then hệ thống từ chối — Org đã có cơ cấu, không áp đè mẫu
```

### OST-TC-039 — Áp mẫu với confirmCode sai → từ chối

- **Trace:** `OST-AC-034` (negative)
- **Precondition:** Org chưa có đơn vị.

```gherkin
Given quản trị đã xem trước mẫu "simple-company"
When gửi yêu cầu áp mẫu với confirmCode không khớp
Then hệ thống từ chối — xác nhận không đúng
```

### OST-TC-040 — Áp mẫu lần hai → từ chối

- **Trace:** `OST-AC-034` (negative — idempotency)
- **Precondition:** Đã áp mẫu lần đầu thành công.

```gherkin
Given mẫu đã được áp thành công, Org có đơn vị
When gửi yêu cầu áp mẫu lần hai với cùng confirmCode
Then hệ thống từ chối — Org đã có cơ cấu
```
