---
kind: AC
module: IAM
feature: iam-auth
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-001 — Đăng nhập site Platform

### IAM-AC-001 — Đăng nhập Platform thành công `[REVIEW]`

- FR: `IAM-FR-001` · BR: `IAM-BR-001`, `IAM-BR-002`, `IAM-BR-011`

```gherkin
Given đội vận hành có tài khoản site Platform đang hoạt động
When đăng nhập bằng tên đăng nhập và mật khẩu đúng
Then nhận được phiên truy cập và phiên làm mới
And phiên không gắn với tenant hay tổ chức nào
```

### IAM-AC-002 — Đăng nhập Platform sai mật khẩu `[REVIEW]`

- FR: `IAM-FR-001` · BR: `IAM-BR-010`

```gherkin
Given tài khoản site Platform tồn tại
When đăng nhập bằng mật khẩu sai
Then báo lỗi đăng nhập
And bộ đếm đăng nhập lỗi tăng thêm 1
```

### IAM-AC-003 — Đăng nhập Platform khi tài khoản đang khoá tạm `[REVIEW]`

- FR: `IAM-FR-001` · BR: `IAM-BR-010`

```gherkin
Given tài khoản bị khoá tạm (lockout chưa hết hạn)
When đăng nhập bằng mật khẩu đúng
Then báo tài khoản đang bị khoá
And không cấp phiên
```

### IAM-AC-004 — Đăng nhập Platform sau khi hết thời gian khoá tạm `[REVIEW]`

- FR: `IAM-FR-001` · BR: `IAM-BR-010`

```gherkin
Given tài khoản bị khoá tạm nhưng thời gian khoá đã hết
When đăng nhập bằng mật khẩu đúng
Then đăng nhập thành công
And nhận được phiên truy cập mới
```

## IAM-FR-002 — Đăng nhập site App qua tên miền

### IAM-AC-005 — Đăng nhập thành công với tài khoản cấp Tổ chức `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-002`, `IAM-BR-003`, `IAM-BR-004`

```gherkin
Given tài khoản thuộc tổ chức O1 của tenant T1
And tên miền đang truy cập gắn với tổ chức O1
When đăng nhập bằng tên đăng nhập và mật khẩu đúng
Then đăng nhập thành công
And vào thẳng vùng làm việc của tổ chức O1
```

### IAM-AC-006 — Đăng nhập thành công với tài khoản cấp Tenant `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-003`, `IAM-BR-004`

```gherkin
Given tài khoản thuộc tenant T1, không gắn tổ chức nào
And tên miền đang truy cập gắn với tenant T1
When đăng nhập bằng tên đăng nhập và mật khẩu đúng
Then đăng nhập thành công
And vào vùng quản trị tenant, không vào thẳng tổ chức nào
```

### IAM-AC-007 — Tên miền không gắn với tenant/tổ chức nào `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-002`

```gherkin
Given tên miền đang truy cập chưa được gắn với tenant hoặc tổ chức nào
When mở trang đăng nhập theo tên miền đó
Then báo lỗi không xác định được tenant/tổ chức
```

### IAM-AC-008 — Tài khoản không thuộc tenant/tổ chức của tên miền đang truy cập `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-004`

```gherkin
Given tài khoản thuộc tổ chức O1
And tên miền đang truy cập gắn với tổ chức O2 (khác O1)
When đăng nhập bằng tên đăng nhập và mật khẩu đúng của tài khoản thuộc O1
Then báo lỗi đăng nhập chung
And không tiết lộ lý do cụ thể (cùng thông báo với sai mật khẩu)
```

### IAM-AC-009 — Đăng nhập khi tenant bị khoá hẳn `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-008`, `IAM-BR-009`

```gherkin
Given tài khoản thuộc tenant T1, mật khẩu đúng
And tenant T1 bị khoá hẳn
When đăng nhập
Then hệ thống xác minh mật khẩu trước, không lộ trạng thái khoá
And sau đó báo không đăng nhập được
```

### IAM-AC-010 — Đăng nhập khi tenant bị khoá ghi `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-009`

```gherkin
Given tài khoản thuộc tenant T1, mật khẩu đúng
And tenant T1 bị khoá ghi (không khoá hẳn)
When đăng nhập
Then đăng nhập thành công
And phiên ở chế độ chỉ đọc
```

### IAM-AC-011 — Đăng nhập sai mật khẩu `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-010`

```gherkin
Given tài khoản tồn tại
When đăng nhập bằng mật khẩu sai
Then báo lỗi đăng nhập
And bộ đếm đăng nhập lỗi tăng thêm 1
```

### IAM-AC-012 — Đăng nhập khi tài khoản đang khoá tạm `[REVIEW]`

- FR: `IAM-FR-002` · BR: `IAM-BR-010`

```gherkin
Given tài khoản bị khoá tạm (lockout chưa hết hạn)
When đăng nhập bằng mật khẩu đúng
Then báo tài khoản đang bị khoá
And không cấp phiên
```

## IAM-FR-003 — Đăng xuất

### IAM-AC-013 — Đăng xuất thành công `[REVIEW]`

- FR: `IAM-FR-003` · BR: `IAM-BR-012`

```gherkin
Given người dùng đã đăng nhập
When chọn đăng xuất
Then phiên hiện tại bị thu hồi ngay
And cần đăng nhập lại để truy cập
```

## IAM-FR-004 — Làm mới phiên bằng phiên làm mới

### IAM-AC-014 — Làm mới phiên thành công `[REVIEW]`

- FR: `IAM-FR-004` · BR: `IAM-BR-011`

```gherkin
Given có phiên làm mới hợp lệ, chưa hết hạn, chưa bị thu hồi
When gửi yêu cầu làm mới phiên
Then nhận phiên truy cập mới và phiên làm mới mới
And thông tin tenant/tổ chức giữ nguyên
```

### IAM-AC-015 — Làm mới phiên khi phiên làm mới đã hết hạn `[REVIEW]`

- FR: `IAM-FR-004` · BR: `IAM-BR-011`

```gherkin
Given phiên làm mới đã hết hạn
When gửi yêu cầu làm mới phiên
Then báo lỗi phiên hết hạn
And yêu cầu đăng nhập lại
```

### IAM-AC-016 — Làm mới phiên sau khi đã bị thu hồi `[REVIEW]`

- FR: `IAM-FR-004` · BR: `IAM-BR-012`

```gherkin
Given tài khoản vừa bị buộc đăng xuất (hoặc vừa đổi mật khẩu) khiến phiên cũ bị thu hồi
When gửi yêu cầu làm mới phiên bằng phiên làm mới cũ
Then báo lỗi phiên không còn hiệu lực
And yêu cầu đăng nhập lại
```

## IAM-FR-005 — Chuyển ngữ cảnh làm việc

### IAM-AC-017 — Chuyển sang tổ chức khác cùng tenant đăng nhập gốc `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-005`, `IAM-BR-006`

```gherkin
Given người dùng đăng nhập tại tenant T1, tổ chức O1
And tổ chức O2 cùng thuộc tenant T1
When chọn chuyển ngữ cảnh sang O2
Then chuyển thành công ngay, không cần quyền riêng
```

### IAM-AC-018 — Chuyển sang tenant con khi có quyền `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-006`

```gherkin
Given người dùng có quyền "chuyển sang tenant con"
And tenant T2 là tenant con của tenant T1 đang đăng nhập
When chọn chuyển ngữ cảnh sang T2
Then chuyển thành công
```

### IAM-AC-019 — Chuyển sang tenant con khi không có quyền `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-006`

```gherkin
Given người dùng không có quyền "chuyển sang tenant con"
When chọn chuyển ngữ cảnh sang tenant con T2
Then bị từ chối
And báo lỗi thiếu quyền
```

### IAM-AC-020 — Mở tổ chức của tenant con khi có đủ hai quyền `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-006`

```gherkin
Given người dùng có cả quyền "chuyển sang tenant con" và "truy cập tổ chức của tenant con"
And đã chuyển ngữ cảnh vào tenant con T2
When chọn mở tổ chức O3 thuộc T2
Then chuyển thành công
```

### IAM-AC-021 — Mở tổ chức của tenant con khi thiếu quyền truy cập tổ chức `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-006`

```gherkin
Given người dùng có quyền "chuyển sang tenant con" nhưng không có quyền "truy cập tổ chức của tenant con"
And đã chuyển ngữ cảnh vào tenant con T2
When chọn mở tổ chức O3 thuộc T2
Then bị từ chối
And báo lỗi thiếu quyền
```

### IAM-AC-022 — Quyền thao tác khi làm việc ở ngữ cảnh phụ vẫn theo tenant gốc `[REVIEW]`

- FR: `IAM-FR-005` · BR: `IAM-BR-007`

```gherkin
Given người dùng có vai trò X tại tenant gốc T1
And đang làm việc tại tenant con T2 sau khi chuyển ngữ cảnh
When thực hiện một thao tác trong T2
Then quyền được kiểm theo vai trò X đã gán tại T1
And không áp dụng vai trò gán riêng tại T2 (nếu có)
```

## IAM-FR-006 — Đổi mật khẩu

### IAM-AC-023 — Đổi mật khẩu thành công `[REVIEW]`

- FR: `IAM-FR-006` · BR: `IAM-BR-017`

```gherkin
Given người dùng đã đăng nhập
When nhập mật khẩu hiện tại đúng và mật khẩu mới hợp lệ, chưa dùng gần đây
Then mật khẩu được cập nhật
```

### IAM-AC-024 — Đổi mật khẩu thu hồi các phiên khác `[REVIEW]`

- FR: `IAM-FR-006` · BR: `IAM-BR-012`

```gherkin
Given người dùng đang có phiên hoạt động trên hai thiết bị A và B
When đổi mật khẩu thành công từ thiết bị A
Then phiên trên thiết bị B bị thu hồi ngay
And phiên trên thiết bị A (vừa đổi) vẫn còn hiệu lực
```

### IAM-AC-025 — Đổi mật khẩu sai mật khẩu hiện tại `[REVIEW]`

- FR: `IAM-FR-006`

```gherkin
Given người dùng đã đăng nhập
When nhập mật khẩu hiện tại sai
Then báo lỗi mật khẩu không đúng
And mật khẩu không thay đổi
```

### IAM-AC-026 — Đổi mật khẩu trùng mật khẩu đã dùng gần đây `[REVIEW]`

- FR: `IAM-FR-006` · BR: `IAM-BR-017`

```gherkin
Given mật khẩu mới nhập trùng với một trong số mật khẩu gần nhất đã dùng
When xác nhận đổi mật khẩu
Then báo lỗi mật khẩu đã dùng gần đây
And mật khẩu không thay đổi
```

## IAM-FR-007 — Bắt buộc đổi mật khẩu khi hết hạn định kỳ

### IAM-AC-027 — Mật khẩu quá hạn buộc đổi trước khi vào hệ thống `[REVIEW]`

- FR: `IAM-FR-007` · BR: `IAM-BR-016`

```gherkin
Given tenant bật chính sách đổi mật khẩu định kỳ
And mật khẩu của tài khoản đã quá tuổi tối đa
When đăng nhập thành công bằng mật khẩu hiện tại
Then hệ thống yêu cầu đổi mật khẩu trước khi vào các chức năng khác
```

### IAM-AC-028 — Tenant tắt chính sách định kỳ thì không bị ép đổi `[REVIEW]`

- FR: `IAM-FR-007` · BR: `IAM-BR-018`

```gherkin
Given tenant tắt chính sách đổi mật khẩu định kỳ
And mật khẩu của tài khoản đã quá tuổi tối đa mặc định
When đăng nhập thành công
Then vào hệ thống bình thường, không bị ép đổi mật khẩu
```

## IAM-FR-008 — Yêu cầu đặt lại mật khẩu (quên mật khẩu)

### IAM-AC-029 — Gửi email đặt lại mật khẩu `[REVIEW]`

- FR: `IAM-FR-008`

```gherkin
Given email tồn tại trong hệ thống
When gửi yêu cầu quên mật khẩu với email đó
Then hệ thống gửi email chứa đường dẫn đặt lại mật khẩu
```

### IAM-AC-030 — Quên mật khẩu với email không tồn tại `[REVIEW]`

- FR: `IAM-FR-008`

```gherkin
Given email không tồn tại trong hệ thống
When gửi yêu cầu quên mật khẩu
Then không gửi email
And không thông báo email không tồn tại (không tiết lộ)
```

## IAM-FR-009 — Đặt lại mật khẩu bằng đường dẫn từ email

### IAM-AC-031 — Đặt lại mật khẩu thành công `[REVIEW]`

- FR: `IAM-FR-009`

```gherkin
Given có đường dẫn đặt lại mật khẩu còn hợp lệ
When nhập mật khẩu mới hợp lệ, chưa dùng gần đây
Then mật khẩu được cập nhật
And đăng nhập bằng mật khẩu mới thành công
```

### IAM-AC-032 — Đường dẫn đặt lại đã hết hạn `[REVIEW]`

- FR: `IAM-FR-009`

```gherkin
Given đường dẫn đặt lại mật khẩu đã hết hạn
When nhập mật khẩu mới
Then báo lỗi đường dẫn không hợp lệ
And mật khẩu không thay đổi
```

### IAM-AC-033 — Đặt lại mật khẩu trùng mật khẩu đã dùng gần đây `[REVIEW]`

- FR: `IAM-FR-009` · BR: `IAM-BR-017`

```gherkin
Given mật khẩu mới nhập trùng với một trong số mật khẩu gần nhất đã dùng
When xác nhận đặt lại mật khẩu
Then báo lỗi mật khẩu đã dùng gần đây
And mật khẩu không thay đổi
```

## IAM-FR-010 — Xem danh sách phiên đăng nhập của chính mình

### IAM-AC-034 — Xem danh sách phiên đăng nhập đang hoạt động `[REVIEW]`

- FR: `IAM-FR-010` · BR: `IAM-BR-013`

```gherkin
Given người dùng đang có phiên hoạt động trên hai thiết bị
When mở màn hình phiên đăng nhập
Then thấy danh sách gồm cả hai phiên, kèm thiết bị và thời điểm gần nhất
And phiên hiện tại được đánh dấu riêng
```

## IAM-FR-011 — Đăng xuất từ xa một phiên của chính mình

### IAM-AC-035 — Đóng một phiên khác thành công `[REVIEW]`

- FR: `IAM-FR-011` · BR: `IAM-BR-012`

```gherkin
Given người dùng đang có phiên trên thiết bị A (hiện tại) và thiết bị B
When chọn đóng phiên trên thiết bị B
Then phiên B bị thu hồi ngay
And lần truy cập kế tiếp từ thiết bị B phải đăng nhập lại
```

### IAM-AC-036 — Không thể đóng phiên của tài khoản khác `[REVIEW]`

- FR: `IAM-FR-011`

```gherkin
Given danh sách phiên chỉ hiển thị phiên của chính người dùng
When thao tác đóng phiên
Then chỉ tác động phiên thuộc tài khoản đang đăng nhập
```

## IAM-FR-012 — Quản trị buộc đăng xuất một tài khoản

### IAM-AC-037 — Quản trị buộc đăng xuất một tài khoản thành công `[REVIEW]`

- FR: `IAM-FR-012` · BR: `IAM-BR-014`

```gherkin
Given quản trị có quyền quản lý tài khoản U1
And U1 đang có phiên hoạt động
When quản trị chọn buộc đăng xuất U1
Then toàn bộ phiên của U1 bị thu hồi ngay
And U1 phải đăng nhập lại ở lần truy cập kế tiếp
```

### IAM-AC-038 — Không có quyền quản lý tài khoản đích `[REVIEW]`

- FR: `IAM-FR-012`

```gherkin
Given quản trị không có quyền quản lý tài khoản U1
When cố buộc đăng xuất U1
Then bị từ chối
And báo lỗi thiếu quyền
```

## IAM-FR-013 — Giới hạn số phiên đăng nhập đồng thời

### IAM-AC-039 — Vượt giới hạn phiên đồng thời tự động đóng phiên cũ nhất `[REVIEW]`

- FR: `IAM-FR-013` · BR: `IAM-BR-015`

```gherkin
Given tài khoản đã đạt số phiên đồng thời tối đa cho phép
When đăng nhập thêm một phiên mới thành công
Then phiên cũ nhất trong số đang hoạt động bị thu hồi
```

### IAM-AC-040 — Chưa đạt giới hạn thì không bị đóng phiên nào `[REVIEW]`

- FR: `IAM-FR-013` · BR: `IAM-BR-015`

```gherkin
Given tài khoản đang có số phiên dưới giới hạn cho phép
When đăng nhập thêm một phiên mới thành công
Then các phiên cũ vẫn giữ nguyên hiệu lực
```

## IAM-FR-014 — Xem hồ sơ cá nhân

### IAM-AC-041 — Xem hồ sơ cá nhân `[REVIEW]`

- FR: `IAM-FR-014`

```gherkin
Given người dùng đã đăng nhập
When mở trang hồ sơ cá nhân
Then thấy tên đăng nhập, email, số điện thoại hiện tại
```

## IAM-FR-015 — Cập nhật hồ sơ cá nhân

### IAM-AC-042 — Cập nhật hồ sơ cá nhân thành công `[REVIEW]`

- FR: `IAM-FR-015`

```gherkin
Given người dùng đã đăng nhập
When sửa email hoặc số điện thoại hợp lệ và lưu
Then thông tin được cập nhật
```

### IAM-AC-043 — Cập nhật hồ sơ khi phiên đã hết hạn `[REVIEW]`

- FR: `IAM-FR-015`

```gherkin
Given phiên đăng nhập đã hết hạn
When cố lưu thay đổi hồ sơ cá nhân
Then báo lỗi yêu cầu đăng nhập lại
And thông tin không được cập nhật
```
