---
kind: UC
module: IAM
feature: iam-data-scope
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-UC-026 — Xem danh sách chính sách phạm vi chuẩn `[REVIEW]`

- Actor: Quản trị viên
- Mục tiêu: Biết hệ thống có sẵn những chính sách phạm vi (policy) chuẩn nào để gán cho vai trò
- Luồng chính:
  1. Mở trang danh sách chính sách
  2. Thấy 7 chính sách chuẩn: mã, tên, mô tả ngắn, số quy tắc, danh sách vai trò đang dùng chính sách này
- Luật liên quan: `IAM-BR-044`, `IAM-BR-045`

## IAM-UC-027 — Xem chi tiết điều kiện một chính sách `[REVIEW]`

- Actor: Quản trị viên
- Mục tiêu: Hiểu rõ một chính sách cho phép thao tác trên dữ liệu nào, trước khi gán cho vai trò
- Luồng chính:
  1. Chọn một chính sách từ danh sách
  2. Thấy chi tiết: các quy tắc của chính sách (vế trái, phép so sánh, vế phải), và việc nhiều quy tắc trong cùng chính sách chỉ cần thoả một quy tắc (quan hệ OR)
- Luật liên quan: `IAM-BR-041`, `IAM-BR-042`, `IAM-BR-043`

## IAM-UC-028 — Hệ thống tự gắn phạm vi khi tạo bản ghi mới `[REVIEW]`

- Actor: Hệ thống (chạy ngầm khi người dùng tạo bất kỳ bản ghi nghiệp vụ nào)
- Mục tiêu: Đảm bảo mọi bản ghi mới luôn có đúng khách thuê, tổ chức và người tạo, không phụ thuộc người dùng tự khai
- Luồng chính:
  1. Người dùng tạo một bản ghi dữ liệu (ví dụ: hoá đơn, đơn hàng)
  2. Hệ thống tự gắn khách thuê, tổ chức theo đúng phạm vi hiện tại của người dùng, và gắn người tạo là chính người dùng đó
- Luật liên quan: `IAM-BR-046`

## IAM-UC-029 — Từ chối đổi phạm vi dữ liệu sang khách thuê/tổ chức khác `[REVIEW]`

- Actor: Người dùng đang sửa một bản ghi dữ liệu
- Mục tiêu: Ngăn việc vô tình hoặc cố ý chuyển một bản ghi sang khách thuê/tổ chức khác
- Điều kiện trước: Người dùng có quyền sửa bản ghi (đã qua kiểm RBAC/ABAC)
- Luồng chính:
  1. Người dùng sửa các trường nghiệp vụ của bản ghi (không đụng đến khách thuê/tổ chức) → lưu thành công
- Luồng lỗi:
  - Yêu cầu sửa đổi khách thuê hoặc tổ chức của bản ghi sang một giá trị khác → hệ thống từ chối
- Luật liên quan: `IAM-BR-046`

## IAM-UC-030 — Hệ thống kiểm tra quyền truy cập theo công thức RBAC AND ABAC `[REVIEW]`

- Actor: Hệ thống (chạy ngầm mỗi khi người dùng gọi một chức năng)
- Mục tiêu: Chỉ cho phép thao tác khi người dùng vừa có quyền hành động (RBAC) vừa đúng phạm vi dữ liệu (ABAC)
- Luồng chính:
  1. Người dùng gọi một chức năng trên một bản ghi dữ liệu
  2. Hệ thống kiểm RBAC: người dùng có permission cho hành động này không
  3. Nếu có — và hành động cần giới hạn phạm vi — hệ thống kiểm ABAC: bản ghi có thoả mọi chính sách (policy) đã gán cho vai trò của người dùng không (mỗi chính sách thoả khi có ít nhất một quy tắc đúng)
  4. Thoả cả hai → cho phép thao tác
- Luồng lỗi:
  - RBAC không thoả → từ chối ngay, không kiểm ABAC
  - RBAC thoả nhưng ABAC không thoả (còn chính sách nào chưa đúng) → từ chối
- Luật liên quan: `IAM-BR-040`, `IAM-BR-041`
