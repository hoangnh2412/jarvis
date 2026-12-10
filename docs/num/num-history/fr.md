---
kind: FR
module: NUM
feature: num-history
version: "—"
status: Draft
traces:
  refines: [NUM-UC-201, NUM-UC-202]
---

# Functional Requirements — num-history (Lịch sử sinh số)

## NUM-FR-201 — Ghi lịch sử tự động `[OK]`

- Để làm gì: Mỗi lần cấp số, nếu mẫu bật lịch sử, hệ thống tự ghi một bản ghi lưu: số đã cấp, chuỗi format, thời điểm, và toàn bộ thông tin phần mềm truyền vào.
- Ai dùng: Hệ thống (tự động, không cần thao tác người dùng)
- Use case: `NUM-UC-101` (cấp số kích hoạt ghi lịch sử)
- Luật đi kèm: `NUM-BR-201` (opt-in), `NUM-BR-202` (nội dung), `NUM-BR-205` (append-only)
- Mẫu tắt lịch sử → không ghi, không tốn tài nguyên.

## NUM-FR-202 — Xem danh sách lịch sử `[OK]`

- Để làm gì: Vận hành xem danh sách bản ghi lịch sử của một mẫu số.
- Ai dùng: Vận hành, Admin Org
- Use case: `NUM-UC-201`
- Hiển thị: số (counter), chuỗi format, thời điểm cấp, trạng thái (còn / đã xoá mềm).
- Lọc: theo khoảng thời gian, theo trạng thái (còn / đã xoá / tất cả).
- Phân trang.

## NUM-FR-203 — Tra cứu theo thông tin đi kèm `[OK]`

- Để làm gì: Vận hành tìm bản ghi lịch sử bằng tên trường và giá trị — ví dụ "invoiceId = X".
- Ai dùng: Vận hành, Admin Org
- Use case: `NUM-UC-201`
- Luật đi kèm: `NUM-BR-203`
- Đầu vào: mẫu số + tên trường + giá trị.
- Đầu ra: danh sách bản ghi khớp (có thể nhiều hơn 1 nếu trùng giá trị ở các lần gọi khác nhau).
- Bản ghi đã xoá mềm không hiện trong kết quả tra cứu (mặc định).

## NUM-FR-204 — Xoá mềm bản ghi lịch sử `[OK]`

- Để làm gì: Vận hành đánh dấu bản ghi đã xử lý xong, giảm danh sách cần theo dõi.
- Ai dùng: Vận hành, Admin Org
- Use case: `NUM-UC-202`
- Luật đi kèm: `NUM-BR-204` (chỉ soft delete), `NUM-BR-205` (không sửa nội dung)
- Yêu cầu xác nhận trước khi xoá.
- Không có thao tác xoá cứng.
