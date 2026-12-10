---
kind: FR
module: NUM
feature: num-template
version: "—"
status: Draft
traces:
  refines: [NUM-UC-001, NUM-UC-002]
---

# Functional Requirements — num-template (Quản lý mẫu số)

## NUM-FR-001 — Tạo mẫu số `[OK]`

- Để làm gì: Admin tạo mẫu số mới cho tổ chức, quy định format và hành vi chuỗi.
- Ai dùng: Admin Org (site Tenant)
- Use case: `NUM-UC-001`
- Luật đi kèm: `NUM-BR-001` (thuộc Org), `NUM-BR-002` (khoá duy nhất), `NUM-BR-003` (cấu trúc)
- Thông tin nhập:
  - Khoá (bắt buộc, duy nhất trong tổ chức, vd. `INVOICE`)
  - Format (bắt buộc, chuỗi có placeholder, vd. `HD-{YYYY}-{SEQ:5}`)
  - Chu kỳ reset (không / năm / quý / tháng, mặc định: không)
  - Bước nhảy (mặc định: 1)
  - Bật/tắt lịch sử (mặc định: tắt)
  - Mô tả (tuỳ chọn)

## NUM-FR-002 — Xem danh sách mẫu số `[OK]`

- Để làm gì: Admin xem tất cả mẫu số của tổ chức, biết mẫu nào đang hoạt động, mẫu nào đã vô hiệu hoá.
- Ai dùng: Admin Org
- Use case: `NUM-UC-001`
- Hiển thị: khoá, format, chu kỳ reset, trạng thái (hoạt động / vô hiệu hoá). Phân trang. Có tìm kiếm theo khoá hoặc mô tả.

## NUM-FR-003 — Xem chi tiết mẫu số `[OK]`

- Để làm gì: Admin xem đầy đủ thông tin mẫu số và danh sách chuỗi đang chạy.
- Ai dùng: Admin Org
- Use case: `NUM-UC-001`, `NUM-UC-002`
- Hiển thị: toàn bộ thông tin mẫu + bảng chuỗi (xem `NUM-FR-006`).

## NUM-FR-004 — Sửa mẫu số `[OK]`

- Để làm gì: Admin đổi format, chu kỳ, bước nhảy, bật/tắt lịch sử, mô tả.
- Ai dùng: Admin Org
- Use case: `NUM-UC-001`
- Luật đi kèm: `NUM-BR-005` (sửa không ảnh hưởng số đã cấp)
- Không cho sửa khoá (khoá là định danh, đổi khoá = tạo mẫu mới).

## NUM-FR-005 — Vô hiệu hoá mẫu số `[OK]`

- Để làm gì: Admin ngừng sử dụng mẫu số. Mẫu đã vô hiệu hoá không cấp số được nhưng dữ liệu còn để tra cứu.
- Ai dùng: Admin Org
- Use case: `NUM-UC-001`
- Luật đi kèm: `NUM-BR-006` (soft delete)
- Yêu cầu xác nhận trước khi vô hiệu hoá.

## NUM-FR-006 — Xem chuỗi hiện tại `[OK]`

- Để làm gì: Admin xem trạng thái các chuỗi đang chạy của một mẫu — mỗi dòng là một bộ (chu kỳ, đơn vị) kèm counter hiện tại và lần cấp cuối.
- Ai dùng: Admin Org
- Use case: `NUM-UC-002`
- Luật đi kèm: `NUM-BR-007`
- Hiển thị: chu kỳ (vd. "2026", "2026-12"), đơn vị (vd. "Hà Nội", trống nếu không tách), counter, lần cấp cuối. Phân trang.

## NUM-FR-007 — Đặt lại counter `[OK]`

- Để làm gì: Admin đặt lại vị trí counter của một chuỗi cụ thể. Dùng khi chuyển đổi hệ thống hoặc xử lý sự cố.
- Ai dùng: Admin Org
- Use case: `NUM-UC-002`
- Luật đi kèm: `NUM-BR-008`
- Giá trị mới ≥ counter hiện tại → chấp nhận.
- Giá trị mới < counter hiện tại → cảnh báo "có thể trùng số", yêu cầu xác nhận rõ ràng (force).
