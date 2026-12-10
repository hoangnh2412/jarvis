---
kind: BR
module: NUM
feature: num-history
version: "—"
status: Draft
---

# Business Rules — num-history (Lịch sử sinh số)

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm. Mục chưa có tag coi như `[REVIEW]`.

## 1. Mục đích & phạm vi

- Khi mẫu số bật lịch sử, mỗi lần cấp số hệ thống tự ghi lại: số đã cấp, thời điểm, và toàn bộ thông tin đi kèm mà phần mềm truyền vào.
- Vận hành dùng lịch sử để **hậu kiểm**: số này cấp cho bản ghi nào, lúc nào, ai yêu cầu.
- Numbering chỉ **lưu và tra cứu** lịch sử — logic đối soát, ghi số vào bản ghi là việc của phần mềm nghiệp vụ.

## 2. Danh mục quy tắc

| ID | Luật | Tag |
|---|---|---|
| `NUM-BR-201` | **Lịch sử tuỳ chọn (opt-in).** Mỗi mẫu số có cờ bật/tắt ghi lịch sử. Tắt → không ghi gì, không tốn tài nguyên. Bật → mỗi lần cấp số tạo một bản ghi lịch sử. Admin bật/tắt bất kỳ lúc nào trong màn hình quản lý mẫu số. | `[OK]` |
| `NUM-BR-202` | **Nội dung lịch sử.** Mỗi bản ghi lưu: số đã cấp (counter + chuỗi đã format), thời điểm cấp, và **toàn bộ thông tin** phần mềm truyền vào lúc gọi — ví dụ mã hoá đơn, mã người tạo, ngày chứng từ. Phần mềm quyết định truyền gì; Numbering lưu nguyên, không lọc. Use case: Phần mềm hoá đơn gọi cấp số và truyền `invoiceId = "X"`, `createdBy = "user-A"`, `invoiceDate = "2026-12-05"`. Lịch sử lưu: số 42, chuỗi `HD-2026-00042`, thời điểm 10:30 UTC, và toàn bộ thông tin trên. | `[OK]` |
| `NUM-BR-203` | **Tra cứu theo thông tin đi kèm.** Vận hành tra cứu lịch sử bằng cách nhập tên trường và giá trị — ví dụ "tìm bản ghi có invoiceId = X". Kết quả trả về số đã cấp, chuỗi format, thời điểm, và toàn bộ thông tin đi kèm. Use case: Vận hành cần biết "số 42 cấp cho hoá đơn nào?" → tra cứu mẫu `INVOICE`, tìm counter = 42 → thấy `invoiceId = "X"`. Hoặc ngược lại: "hoá đơn X được cấp số mấy?" → tìm `invoiceId = "X"` → thấy counter = 42. | `[OK]` |
| `NUM-BR-204` | **Chỉ xoá mềm (soft delete).** Bản ghi lịch sử chỉ được đánh dấu đã xoá, **không** được xoá cứng khỏi cơ sở dữ liệu. Mục đích: luôn còn dấu vết để truy vết khi cần, kể cả bản ghi đã xoá mềm vẫn tồn tại trong hệ thống. | `[OK]` |
| `NUM-BR-205` | **Lịch sử chỉ ghi thêm.** Bản ghi lịch sử không sửa được — chỉ ghi thêm (append-only) hoặc xoá mềm. Không có thao tác cập nhật nội dung bản ghi đã ghi. | `[OK]` |

## 3. Màn hình quản lý

| Màn hình | Mô tả | Ai dùng |
|----------|-------|---------|
| Danh sách lịch sử | Bảng lịch sử sinh số theo mẫu: số, chuỗi format, thời điểm, trạng thái (còn/đã xoá). Lọc theo khoảng thời gian. Phân trang | Vận hành, Admin Org |
| Tra cứu theo context | Tìm kiếm bằng tên trường + giá trị (vd. `invoiceId = "X"`). Kết quả hiện đầy đủ thông tin bản ghi | Vận hành |
| Xoá mềm | Nút xoá mềm trên từng bản ghi. Xác nhận trước khi xoá. Bản ghi đã xoá vẫn hiện trong danh sách (đánh dấu "đã xoá"), có thể lọc ẩn/hiện | Vận hành, Admin Org |

## 4. Ngoài phạm vi

- Logic hậu kiểm, đối soát (vd. ghi số vào bản ghi khi phát hiện thiếu) → phần mềm nghiệp vụ. Numbering chỉ cung cấp dữ liệu.
- Xoá cứng lịch sử → không hỗ trợ.
- Báo cáo thống kê (bao nhiêu số đã cấp, tốc độ cấp) → TBD.

## 5. Nhật ký thay đổi

_(chưa có — tài liệu mới)_
