---
kind: FR
module: IAM
feature: iam-auth
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-001 — Đăng nhập site Platform `[REVIEW]`

- Để làm gì: Cho đội vận hành nền tảng đăng nhập bằng tên đăng nhập + mật khẩu, nhận phiên truy cập + phiên làm mới để vào site Platform
- Ai dùng: Đội vận hành nền tảng
- Use case: `IAM-UC-001`
- Luật đi kèm: `IAM-BR-001`, `IAM-BR-002`, `IAM-BR-010`, `IAM-BR-011`
- Priority: Must

## IAM-FR-002 — Đăng nhập site App qua tên miền `[REVIEW]`

- Để làm gì: Cho người dùng khách thuê đăng nhập bằng tên đăng nhập + mật khẩu; hệ thống tự nhận diện tenant/tổ chức theo tên miền truy cập, không cần chọn thủ công
- Ai dùng: Người dùng của khách thuê (tài khoản cấp Tenant hoặc cấp Tổ chức)
- Use case: `IAM-UC-002`
- Luật đi kèm: `IAM-BR-001`, `IAM-BR-002`, `IAM-BR-003`, `IAM-BR-004`, `IAM-BR-008`, `IAM-BR-009`, `IAM-BR-010`, `IAM-BR-011`
- Priority: Must

## IAM-FR-003 — Đăng xuất `[REVIEW]`

- Để làm gì: Kết thúc phiên đăng nhập hiện tại; thu hồi ngay, cần đăng nhập lại để dùng tiếp
- Ai dùng: Người đã đăng nhập (cả hai site)
- Use case: `IAM-UC-003`
- Luật đi kèm: `IAM-BR-012`
- Priority: Must

## IAM-FR-004 — Làm mới phiên bằng phiên làm mới `[REVIEW]`

- Để làm gì: Cho ứng dụng client lấy phiên truy cập mới bằng phiên làm mới, không cần nhập lại mật khẩu
- Ai dùng: Ứng dụng client (cả hai site)
- Use case: `IAM-UC-004`
- Luật đi kèm: `IAM-BR-011`, `IAM-BR-012`
- Priority: Must

## IAM-FR-005 — Chuyển ngữ cảnh làm việc `[REVIEW]`

- Để làm gì: Cho người dùng site App tạm thời làm việc trong tổ chức khác, tenant con, hoặc tổ chức của tenant con mà không cần đăng nhập lại; quyền thao tác vẫn theo vai trò ở tenant gốc
- Ai dùng: Người đã đăng nhập site App, có quyền chuyển ngữ cảnh tương ứng
- Use case: `IAM-UC-005`
- Luật đi kèm: `IAM-BR-005`, `IAM-BR-006`, `IAM-BR-007`
- Priority: Must

## IAM-FR-006 — Đổi mật khẩu `[REVIEW]`

- Để làm gì: Cho người đã đăng nhập đổi mật khẩu, xác minh mật khẩu hiện tại và chặn tái dùng mật khẩu cũ; sau khi đổi, thu hồi mọi phiên khác
- Ai dùng: Người đã đăng nhập (cả hai site)
- Use case: `IAM-UC-006`
- Luật đi kèm: `IAM-BR-012`, `IAM-BR-017`
- Priority: Must
- Ghi chú: Hoạt động được ngay cả khi tenant/tổ chức đang bị khoá ghi

## IAM-FR-007 — Bắt buộc đổi mật khẩu khi hết hạn định kỳ `[REVIEW]`

- Để làm gì: Khi mật khẩu quá tuổi tối đa theo cấu hình tenant, buộc người dùng đổi mật khẩu trước khi tiếp tục dùng hệ thống
- Ai dùng: Người đã đăng nhập, thuộc tenant bật chính sách đổi mật khẩu định kỳ
- Use case: `IAM-UC-006`
- Luật đi kèm: `IAM-BR-016`, `IAM-BR-018`
- Priority: Should

## IAM-FR-008 — Yêu cầu đặt lại mật khẩu (quên mật khẩu) `[REVIEW]`

- Để làm gì: Gửi email chứa đường dẫn đặt lại mật khẩu khi người dùng quên mật khẩu; không tiết lộ email có tồn tại hay không
- Ai dùng: Người chưa đăng nhập
- Use case: `IAM-UC-007`
- Priority: Should

## IAM-FR-009 — Đặt lại mật khẩu bằng đường dẫn từ email `[REVIEW]`

- Để làm gì: Cho người dùng đặt mật khẩu mới bằng đường dẫn nhận từ email; chặn tái dùng mật khẩu cũ; sau khi đặt lại, thu hồi mọi phiên hiện có của tài khoản
- Ai dùng: Người chưa đăng nhập
- Use case: `IAM-UC-007`
- Luật đi kèm: `IAM-BR-012`, `IAM-BR-017`
- Priority: Should

## IAM-FR-010 — Xem danh sách phiên đăng nhập của chính mình `[REVIEW]`

- Để làm gì: Cho người dùng xem các phiên đăng nhập đang hoạt động của chính mình (thiết bị, thời điểm), nhận biết phiên lạ
- Ai dùng: Người đã đăng nhập (cả hai site)
- Use case: `IAM-UC-008`
- Luật đi kèm: `IAM-BR-013`
- Priority: Should

## IAM-FR-011 — Đăng xuất từ xa một phiên của chính mình `[REVIEW]`

- Để làm gì: Cho người dùng chủ động kết thúc một phiên đăng nhập khác của chính mình (ví dụ quên đăng xuất ở máy khác)
- Ai dùng: Người đã đăng nhập (cả hai site)
- Use case: `IAM-UC-008`
- Luật đi kèm: `IAM-BR-012`, `IAM-BR-013`
- Priority: Should

## IAM-FR-012 — Quản trị buộc đăng xuất một tài khoản `[REVIEW]`

- Để làm gì: Cho quản trị có quyền quản lý người dùng chấm dứt ngay toàn bộ phiên đăng nhập của một tài khoản khác
- Ai dùng: Quản trị có quyền quản lý tài khoản đích
- Use case: `IAM-UC-009`
- Luật đi kèm: `IAM-BR-012`, `IAM-BR-014`
- Priority: Should

## IAM-FR-013 — Giới hạn số phiên đăng nhập đồng thời `[REVIEW]`

- Để làm gì: Khi một tài khoản vượt số phiên đồng thời cho phép, tự động đóng phiên cũ nhất để mở phiên mới
- Ai dùng: Hệ thống (áp dụng tự động lúc đăng nhập)
- Use case: `IAM-UC-002`
- Luật đi kèm: `IAM-BR-015`
- Priority: Should

## IAM-FR-014 — Xem hồ sơ cá nhân `[REVIEW]`

- Để làm gì: Cho người đã đăng nhập xem thông tin cá nhân: tên đăng nhập, email, số điện thoại
- Ai dùng: Người đã đăng nhập (site App)
- Use case: `IAM-UC-010`
- Priority: Should

## IAM-FR-015 — Cập nhật hồ sơ cá nhân `[REVIEW]`

- Để làm gì: Cho người đã đăng nhập sửa email và số điện thoại của mình
- Ai dùng: Người đã đăng nhập (site App)
- Use case: `IAM-UC-010`
- Priority: Should
