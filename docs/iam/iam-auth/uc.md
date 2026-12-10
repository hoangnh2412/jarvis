---
kind: UC
module: IAM
feature: iam-auth
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-UC-001 — Đăng nhập site Platform `[REVIEW]`

- Actor: Đội vận hành nền tảng (Platform operator)
- Mục tiêu: Vào site Platform để quản lý tenant, tổ chức, người dùng nền tảng, cấu hình chung
- Điều kiện trước: Có tài khoản site Platform đang hoạt động (không bị khoá)
- Luồng chính:
  1. Mở trang đăng nhập site Platform
  2. Nhập tên đăng nhập và mật khẩu
  3. Hệ thống xác minh thông tin → cấp phiên truy cập + phiên làm mới
  4. Vào trang chính site Platform
- Luồng lỗi:
  - Sai mật khẩu → báo lỗi, tăng bộ đếm lỗi (`IAM-BR-010`)
  - Tài khoản bị khoá tạm → báo khoá, hết hạn thì thử lại
- Luật liên quan: `IAM-BR-001`, `IAM-BR-002`, `IAM-BR-010`, `IAM-BR-011`

## IAM-UC-002 — Đăng nhập site App qua tên miền `[REVIEW]`

- Actor: Người dùng của khách thuê — tài khoản cấp Tenant hoặc cấp Tổ chức
- Mục tiêu: Vào đúng tenant/tổ chức của mình mà không cần tự chọn
- Điều kiện trước: Tên miền truy cập đã gắn với đúng tenant (và tổ chức, nếu là tên miền riêng của tổ chức); tài khoản đang hoạt động
- Luồng chính:
  1. Mở trang đăng nhập theo tên miền của tenant/tổ chức mình
  2. Nhập tên đăng nhập và mật khẩu
  3. Hệ thống nhận diện tenant (và tổ chức, nếu có) theo tên miền (`IAM-BR-002`)
  4. Xác minh mật khẩu đúng → kiểm trạng thái khoá tenant/tổ chức (`IAM-BR-008`)
  5. Tài khoản cấp Tổ chức → vào thẳng vùng làm việc của tổ chức; tài khoản cấp Tenant → vào vùng quản trị tenant (`IAM-BR-004`)
  6. Cấp phiên truy cập + phiên làm mới
- Luồng thay thế:
  - Tenant/tổ chức bị khoá ghi → đăng nhập thành công, phiên ở chế độ chỉ đọc (`IAM-BR-009`)
  - Vượt giới hạn phiên đồng thời → phiên cũ nhất tự động bị đăng xuất (`IAM-BR-015`)
- Luồng lỗi:
  - Tên miền không gắn với tenant/tổ chức nào → báo lỗi
  - Tài khoản không thuộc tenant/tổ chức của tên miền đang truy cập → báo lỗi đăng nhập chung, không tiết lộ lý do
  - Sai mật khẩu → báo lỗi, tăng bộ đếm lỗi
  - Tenant/tổ chức bị khoá hẳn → không đăng nhập được (`IAM-BR-009`)
- Luật liên quan: `IAM-BR-001`, `IAM-BR-002`, `IAM-BR-003`, `IAM-BR-004`, `IAM-BR-008`, `IAM-BR-009`, `IAM-BR-010`, `IAM-BR-011`, `IAM-BR-015`

## IAM-UC-003 — Đăng xuất `[REVIEW]`

- Actor: Người đã đăng nhập (cả hai site)
- Mục tiêu: Kết thúc phiên làm việc hiện tại
- Luồng chính:
  1. Chọn đăng xuất
  2. Hệ thống thu hồi phiên hiện tại (`IAM-BR-012`)
  3. Về trang đăng nhập
- Luật liên quan: `IAM-BR-012`

## IAM-UC-004 — Làm mới phiên (refresh token) `[REVIEW]`

- Actor: Ứng dụng client (cả hai site)
- Mục tiêu: Lấy phiên truy cập mới mà không cần đăng nhập lại
- Điều kiện trước: Phiên làm mới còn hợp lệ, chưa hết hạn, chưa bị thu hồi
- Luồng chính:
  1. Client gửi yêu cầu làm mới kèm phiên làm mới hiện có
  2. Hệ thống xác minh → cấp phiên truy cập mới + phiên làm mới mới
- Luồng lỗi:
  - Phiên làm mới hết hạn, không hợp lệ, hoặc đã bị thu hồi → yêu cầu đăng nhập lại
- Luật liên quan: `IAM-BR-011`, `IAM-BR-012`

## IAM-UC-005 — Chuyển ngữ cảnh làm việc `[REVIEW]`

- Actor: Người dùng đã đăng nhập site App
- Mục tiêu: Tạm thời làm việc trong một tổ chức khác, tenant con, hoặc tổ chức của tenant con — vẫn giữ quyền của mình ở tenant đăng nhập gốc
- Điều kiện trước: Đã đăng nhập site App
- Luồng chính — **tài khoản cấp Tenant** (phạm vi đăng nhập gốc là tenant, không gắn tổ chức):
  1. Chọn "chuyển ngữ cảnh làm việc" → chọn tổ chức/tenant đích
  2. Hệ thống kiểm phạm vi đích:
     - Tổ chức bất kỳ **trong cùng tenant gốc** → cho qua ngay, không cần quyền
     - **Tenant con** → cần quyền "chuyển sang tenant con" (`Tenant.SwitchChild`)
     - **Tổ chức của tenant con** → cần thêm quyền "truy cập tổ chức của tenant con" (`Tenant.AccessChildOrg`), ngoài quyền `Tenant.SwitchChild`
  3. Chuyển ngữ cảnh thành công → màn hình hiển thị đang làm việc tại đích; quyền thao tác vẫn theo vai trò ở tenant gốc (`IAM-BR-007`)
  4. Người dùng rời ngữ cảnh phụ bất kỳ lúc nào → quay lại phạm vi đăng nhập gốc
- Luồng chính — **tài khoản cấp Org** (phạm vi đăng nhập gốc là một tổ chức cụ thể):
  1. Chọn "chuyển ngữ cảnh làm việc" → chọn tổ chức đích
  2. Hệ thống kiểm phạm vi đích:
     - Tổ chức khác **trong cùng tenant** → cho qua ngay, không cần quyền
     - **Tenant con** hoặc **tổ chức của tenant con** → luôn từ chối — tài khoản cấp Org không có scope tenant nên không có cơ sở để mở rộng xuống tenant con
  3. Chuyển ngữ cảnh thành công → màn hình hiển thị đang làm việc tại đích; quyền thao tác vẫn theo vai trò ở tổ chức đăng nhập gốc (`IAM-BR-007`)
  4. Người dùng rời ngữ cảnh phụ bất kỳ lúc nào → quay lại phạm vi đăng nhập gốc
- Luồng lỗi:
  - Tài khoản cấp Tenant thiếu quyền tương ứng với đích (tenant con / tổ chức của tenant con) → từ chối, báo lỗi
  - Tài khoản cấp Org chọn đích là tenant con hoặc tổ chức của tenant con → từ chối, báo lỗi không có phạm vi tenant
- Luật liên quan: `IAM-BR-003`, `IAM-BR-005`, `IAM-BR-006`, `IAM-BR-007`

## IAM-UC-006 — Đổi mật khẩu `[REVIEW]`

- Actor: Người đã đăng nhập (cả hai site)
- Mục tiêu: Thay mật khẩu hiện tại bằng mật khẩu mới
- Điều kiện trước: Đã đăng nhập
- Luồng chính:
  1. Nhập mật khẩu hiện tại và mật khẩu mới
  2. Hệ thống xác minh mật khẩu hiện tại đúng, kiểm mật khẩu mới không trùng mật khẩu đã dùng gần đây (`IAM-BR-017`) → cập nhật mật khẩu
  3. Hệ thống thu hồi mọi phiên đăng nhập khác đang hoạt động, chỉ giữ phiên vừa đổi mật khẩu (`IAM-BR-012`)
- Luồng thay thế:
  - Mật khẩu quá hạn tuổi tối đa → hệ thống bắt đổi mật khẩu trước khi vào hệ thống (`IAM-BR-016`)
- Luồng lỗi:
  - Mật khẩu hiện tại sai → báo lỗi
  - Mật khẩu mới trùng mật khẩu đã dùng gần đây → báo lỗi
- Luật liên quan: `IAM-BR-012`, `IAM-BR-016`, `IAM-BR-017`, `IAM-BR-018`

## IAM-UC-007 — Quên mật khẩu → đặt lại `[REVIEW]`

- Actor: Người dùng chưa đăng nhập
- Mục tiêu: Lấy lại quyền truy cập khi quên mật khẩu
- Luồng chính:
  1. Nhập email đã đăng ký
  2. Hệ thống gửi email chứa đường dẫn đặt lại mật khẩu (nếu email tồn tại; không tiết lộ email có hay không)
  3. Mở đường dẫn, nhập mật khẩu mới
  4. Hệ thống xác minh đường dẫn còn hợp lệ, mật khẩu mới không trùng mật khẩu đã dùng gần đây → cập nhật mật khẩu, thu hồi mọi phiên đăng nhập hiện có của tài khoản (`IAM-BR-012`)
- Luồng lỗi:
  - Đường dẫn hết hạn hoặc không hợp lệ → báo lỗi
  - Mật khẩu mới trùng mật khẩu đã dùng gần đây → báo lỗi
- Luật liên quan: `IAM-BR-012`, `IAM-BR-017`

## IAM-UC-008 — Xem và quản lý phiên đăng nhập của chính mình `[REVIEW]`

- Actor: Người đã đăng nhập (cả hai site)
- Mục tiêu: Theo dõi và chủ động đóng phiên đăng nhập trên thiết bị khác
- Luồng chính:
  1. Mở màn hình phiên đăng nhập
  2. Xem danh sách phiên đang hoạt động (thiết bị, thời điểm đăng nhập/sử dụng gần nhất, đánh dấu phiên hiện tại)
  3. Chọn một phiên khác → xác nhận đóng
  4. Phiên đó bị thu hồi ngay, lần truy cập kế tiếp từ thiết bị đó phải đăng nhập lại
- Luật liên quan: `IAM-BR-012`, `IAM-BR-013`

## IAM-UC-009 — Quản trị buộc đăng xuất tài khoản khác `[REVIEW]`

- Actor: Quản trị có quyền quản lý người dùng
- Mục tiêu: Chấm dứt ngay toàn bộ phiên đăng nhập của một tài khoản khác (ví dụ nghi ngờ lộ mật khẩu, nhân viên nghỉ việc gấp)
- Điều kiện trước: Có quyền quản lý tài khoản đó
- Luồng chính:
  1. Mở hồ sơ tài khoản cần xử lý
  2. Chọn "buộc đăng xuất"
  3. Xác nhận → toàn bộ phiên của tài khoản đó bị thu hồi ngay
- Luồng lỗi:
  - Không có quyền quản lý tài khoản đó → từ chối
- Luật liên quan: `IAM-BR-012`, `IAM-BR-014`

## IAM-UC-010 — Xem và cập nhật hồ sơ cá nhân `[REVIEW]`

- Actor: Người đã đăng nhập (site App)
- Mục tiêu: Xem và sửa thông tin cá nhân (email, số điện thoại)
- Luồng chính:
  1. Mở trang hồ sơ cá nhân → thấy tên đăng nhập, email, số điện thoại
  2. Sửa email hoặc số điện thoại → lưu
- Luồng lỗi:
  - Phiên hết hạn → yêu cầu đăng nhập lại
