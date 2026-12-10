---
kind: FR
module: IAM
feature: iam-data-scope
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-035 — Xem danh sách chính sách phạm vi chuẩn `[REVIEW]`

- Để làm gì: Hiển thị 7 chính sách phạm vi chuẩn (seed) có sẵn trong hệ thống: mã, tên, mô tả, số quy tắc, vai trò nào đang dùng. Dùng làm danh sách để chọn gán cho vai trò ở feature `iam-roles`
- Ai dùng: Quản trị viên
- Use case: `IAM-UC-026`
- Luật đi kèm: `IAM-BR-044`, `IAM-BR-045`
- Priority: Must

## IAM-FR-036 — Xem chi tiết điều kiện một chính sách `[REVIEW]`

- Để làm gì: Hiển thị các quy tắc của một chính sách (vế trái, phép so sánh, vế phải) và cách các quy tắc kết hợp với nhau (thoả một quy tắc là đủ)
- Ai dùng: Quản trị viên (trước khi gán chính sách cho vai trò)
- Use case: `IAM-UC-027`
- Luật đi kèm: `IAM-BR-041`, `IAM-BR-042`, `IAM-BR-043`
- Priority: Must

## IAM-FR-037 — Tự động gắn phạm vi khi tạo bản ghi mới `[REVIEW]`

- Để làm gì: Khi tạo bất kỳ bản ghi dữ liệu nào, hệ thống tự gắn khách thuê, tổ chức, người tạo theo đúng phạm vi của người đang thao tác — người dùng không tự nhập các thông tin này
- Ai dùng: Hệ thống (áp dụng cho mọi chức năng tạo dữ liệu)
- Use case: `IAM-UC-028`
- Luật đi kèm: `IAM-BR-046`
- Priority: Must

## IAM-FR-038 — Chặn đổi phạm vi dữ liệu sang khách thuê/tổ chức khác `[REVIEW]`

- Để làm gì: Khi sửa một bản ghi, chặn mọi yêu cầu đổi khách thuê hoặc tổ chức của bản ghi đó sang một giá trị khác với lúc tạo
- Ai dùng: Hệ thống (áp dụng cho mọi chức năng sửa dữ liệu)
- Use case: `IAM-UC-029`
- Luật đi kèm: `IAM-BR-046`
- Priority: Must

## IAM-FR-039 — Kiểm tra quyền truy cập theo công thức RBAC AND ABAC `[REVIEW]`

- Để làm gì: Mỗi khi người dùng gọi một chức năng, kiểm quyền hành động (RBAC) trước; nếu đạt và chức năng cần giới hạn phạm vi thì kiểm tiếp chính sách phạm vi (ABAC) đã gán cho vai trò của người dùng. RBAC không đạt thì từ chối ngay, không kiểm ABAC
- Ai dùng: Hệ thống (áp dụng cho mọi chức năng cần phân quyền)
- Use case: `IAM-UC-030`
- Luật đi kèm: `IAM-BR-040`, `IAM-BR-041`
- Priority: Must

## IAM-FR-040 — Áp dụng phạm vi theo cây cơ cấu tổ chức `[REVIEW]`

- Để làm gì: Cho phép một vai trò được gán chính sách "trong phạm vi đơn vị và các đơn vị con" (WithinOuSubtree), dùng cho nghiệp vụ duyệt/xem theo phòng ban cha-con (ví dụ: trưởng phòng cha duyệt được hồ sơ của phòng con)
- Ai dùng: Quản trị viên (khi gán policy), hệ thống (khi kiểm tra quyền)
- Use case: `IAM-UC-030`
- Luật đi kèm: `IAM-BR-045`
- Priority: Should

## IAM-FR-041 — Ghi nhận yêu cầu chính sách phạm vi mới `[REVIEW]`

- Để làm gì: Khi 7 chính sách chuẩn chưa đáp ứng được nhu cầu nghiệp vụ, cho phép quản trị viên gửi yêu cầu bổ sung chính sách mới tới đội phát triển — không tự tạo được chính sách qua giao diện quản trị
- Ai dùng: Quản trị viên
- Use case: `IAM-UC-026`
- Luật đi kèm: `IAM-BR-044`
- Priority: Should
