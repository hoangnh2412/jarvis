---
kind: UC
module: NUM
feature: num-history
version: "—"
status: Draft
---

# Use Cases — num-history (Lịch sử sinh số)

## 1. Danh mục tác nhân

| Actor | Tên | Mô tả | Loại |
|-------|-----|-------|------|
| Vận hành | Nhân viên vận hành | Người hậu kiểm, đối soát số đã cấp | Primary |
| Admin Org | Quản trị viên tổ chức | Xem lịch sử của tổ chức mình | Primary |
| Hệ thống | Numbering | Tự ghi lịch sử khi cấp số (nếu mẫu bật) | System |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace BR |
|-------|-----|-------------|----------|----------|
| NUM-UC-201 | Tra cứu lịch sử sinh số | Vận hành / Admin Org | Must | NUM-BR-201..203 |
| NUM-UC-202 | Xoá mềm bản ghi lịch sử | Vận hành / Admin Org | Should | NUM-BR-204, NUM-BR-205 |

## 3. Đặc tả use case

### NUM-UC-201 — Tra cứu lịch sử sinh số `[OK]`

- **Actor:** Vận hành hoặc Admin Org
- **Mục đích:** Tìm số đã cấp cho bản ghi nào, hoặc ngược lại tìm bản ghi nào được cấp số nào. Dùng để hậu kiểm khi số bị mất, không khớp, hoặc cần đối soát.
- **Tiền điều kiện:** Mẫu số đã bật ghi lịch sử.

**Luồng chính — Xem danh sách:**

1. Vận hành mở màn hình "Lịch sử sinh số".
2. Chọn mẫu số (vd. `INVOICE`).
3. Hệ thống hiện danh sách: số, chuỗi format, thời điểm cấp, trạng thái (còn / đã xoá). Lọc theo khoảng thời gian. Phân trang.

**Luồng thay thế — Tra cứu theo thông tin đi kèm:**

1. Vận hành nhập tên trường (vd. `invoiceId`) và giá trị (vd. `X`).
2. Hệ thống tìm bản ghi lịch sử khớp → hiện đầy đủ: số, chuỗi format, thời điểm, và toàn bộ thông tin đi kèm.

**Use case — Hậu kiểm:** Phần mềm hoá đơn gọi Numbering lấy số 42 cho hoá đơn X, nhưng lưu số vào hoá đơn thất bại. Vận hành vào lịch sử, tìm `invoiceId = X` → thấy số 42 đã cấp lúc 10:30 cho hoá đơn X → xử lý ghi lại số 42 vào hoá đơn X.

**Use case — Tra ngược:** "Số 42 cấp cho ai?" → vận hành tìm counter = 42 trong mẫu `INVOICE` → thấy `invoiceId = X`, `createdBy = user-A`.

### NUM-UC-202 — Xoá mềm bản ghi lịch sử `[OK]`

- **Actor:** Vận hành hoặc Admin Org
- **Mục đích:** Đánh dấu bản ghi lịch sử đã xử lý xong, giảm bớt danh sách cần theo dõi.
- **Tiền điều kiện:** Bản ghi lịch sử tồn tại và chưa bị xoá mềm.

**Luồng chính:**

1. Vận hành chọn bản ghi → "Xoá".
2. Hệ thống yêu cầu xác nhận.
3. Xác nhận → đánh dấu "đã xoá", ghi thời điểm xoá. Bản ghi vẫn tồn tại trong cơ sở dữ liệu.

**Lưu ý:** Bản ghi đã xoá mềm vẫn hiện trong danh sách (đánh dấu "đã xoá"), có thể lọc ẩn/hiện. Không có thao tác xoá cứng.
