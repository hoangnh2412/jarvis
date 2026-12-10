---
kind: UC
module: IAM
feature: iam-users
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-UC-011 — Tạo người dùng `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Thêm một tài khoản mới vào đúng phạm vi (cấp Tenant hoặc cấp Org), gán vai trò
- Điều kiện trước: Đã đăng nhập, có quyền quản lý người dùng trong phạm vi định tạo; mọi vai trò gán cho người mới phải có cấp thấp hơn cấp cao nhất của người thao tác (`IAM-BR-028`)

### Luồng theo vai

**Admin Platform:**

1. Mở đúng khách thuê hoặc tổ chức muốn tạo người dùng (`IAM-BR-022`) — Admin không có "danh sách người dùng toàn hệ thống"
2. Nhập thông tin: tên đăng nhập, email, mật khẩu, tên hiển thị
3. Chọn cấp phạm vi: **cấp Tenant** (không gắn tổ chức) hoặc **cấp Org** (chọn tổ chức trong khách thuê đang mở)
4. Chọn một hoặc nhiều vai trò → hệ thống kiểm role governance → tạo tài khoản

**TenantAdmin:**

1. Nhập thông tin: tên đăng nhập, email, mật khẩu, tên hiển thị
2. Chọn cấp phạm vi:
   - **Cấp Tenant** — không gắn tổ chức, người dùng mới làm việc trong phạm vi toàn khách thuê
   - **Cấp Org** — chọn đúng một tổ chức trong khách thuê của mình
3. Chọn một hoặc nhiều vai trò → hệ thống kiểm role governance → tạo tài khoản
4. Nếu được cấp quyền quản lý khách thuê con (`IAM-BR-023`): có thể chuyển sang khách thuê con rồi tạo người dùng trong đó theo cùng luồng

**OrgAdmin:**

1. Nhập thông tin: tên đăng nhập, email, mật khẩu, tên hiển thị
2. Phạm vi mặc định là **cấp Org**, gắn đúng tổ chức của OrgAdmin — không chọn được cấp Tenant và không chọn được tổ chức khác (`IAM-BR-024`)
3. Chọn một hoặc nhiều vai trò → hệ thống kiểm role governance → tạo tài khoản

- Luồng lỗi:
  - Tên đăng nhập trùng trong cùng tenant → thông báo lỗi
  - Vai trò chọn có cấp ≥ cấp cao nhất của người thao tác → từ chối (`IAM-BR-028`)
  - TenantAdmin tạo người dùng ở khách thuê con khi chưa được cấp quyền → từ chối (`IAM-BR-023`)
  - OrgAdmin chọn tổ chức khác tổ chức của mình hoặc chọn cấp Tenant → từ chối (`IAM-BR-024`)
- Luật liên quan: `IAM-BR-020`, `IAM-BR-022`, `IAM-BR-023`, `IAM-BR-024`, `IAM-BR-025`, `IAM-BR-028`, `IAM-BR-029`

## IAM-UC-012 — Xem danh sách người dùng `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Xem danh sách người dùng trong phạm vi mình được quản lý

### Luồng theo vai

**Admin Platform:**

1. Chọn khách thuê hoặc tổ chức muốn xem trước (`IAM-BR-022`) — không có danh sách gộp toàn hệ thống
2. Thấy danh sách người dùng trong phạm vi đã chọn

**TenantAdmin:**

1. Mở danh sách người dùng → thấy toàn bộ người dùng trong khách thuê của mình: người cấp Tenant và người ở mọi tổ chức trong khách thuê
2. Nếu được cấp quyền mở rộng (`IAM-BR-023`): thấy thêm người dùng ở khách thuê con và các tổ chức trong khách thuê con

**OrgAdmin:**

1. Mở danh sách người dùng → chỉ thấy người dùng trong tổ chức của mình (`IAM-BR-024`)
2. Không thấy người dùng ở tổ chức khác hay người dùng cấp Tenant

- Hiển thị: tên đăng nhập, email, vai trò (có thể nhiều), trạng thái (hoạt động / vô hiệu hoá), phạm vi (Tenant / Org + tên tổ chức)
- Luật liên quan: `IAM-BR-022`, `IAM-BR-023`, `IAM-BR-024`, `IAM-BR-025`, `IAM-BR-029`

## IAM-UC-013 — Xem chi tiết người dùng `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Xem thông tin đầy đủ của một người dùng
- Điều kiện trước: Người dùng đích nằm trong phạm vi mình được quản lý (`IAM-BR-022`/`023`/`024`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê hoặc tổ chức → chọn người dùng từ danh sách
2. Thấy chi tiết: thông tin tài khoản (tên, email, SĐT, tên hiển thị), toàn bộ vai trò đã gán, phạm vi (Tenant / Org + tên tổ chức), đơn vị tổ chức (nếu có)

**TenantAdmin:**

1. Chọn người dùng từ danh sách (trong khách thuê của mình, hoặc khách thuê con nếu có quyền mở rộng)
2. Thấy chi tiết tương tự

**OrgAdmin:**

1. Chọn người dùng từ danh sách (chỉ người trong tổ chức mình)
2. Thấy chi tiết tương tự

- Luật liên quan: `IAM-BR-025`, `IAM-BR-026`, `IAM-BR-029`

## IAM-UC-014 — Cập nhật thông tin người dùng `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Sửa thông tin người dùng (email, SĐT, tên hiển thị, trạng thái, vai trò, đơn vị tổ chức)
- Điều kiện trước: Người dùng đích nằm trong phạm vi mình quản lý; cấp vai trò cao nhất của người thao tác cao hơn cấp cao nhất hiện tại của người dùng đích (`IAM-BR-028`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê hoặc tổ chức → mở chi tiết người dùng
2. Sửa thông tin cần thay đổi; thêm hoặc bớt vai trò; đổi đơn vị tổ chức (tối đa một đơn vị — `IAM-BR-026`) → lưu
3. Hệ thống kiểm role governance cho mọi vai trò mới gán → cập nhật

**TenantAdmin:**

1. Mở chi tiết người dùng (trong khách thuê mình, hoặc khách thuê con nếu có quyền mở rộng)
2. Sửa thông tin, thêm hoặc bớt vai trò, đổi đơn vị tổ chức → lưu
3. Hệ thống kiểm role governance → cập nhật

**OrgAdmin:**

1. Mở chi tiết người dùng (chỉ người trong tổ chức mình — `IAM-BR-024`)
2. Sửa thông tin, thêm hoặc bớt vai trò, đổi đơn vị tổ chức → lưu
3. Hệ thống kiểm role governance → cập nhật

- Luồng lỗi:
  - Người dùng đích có cấp vai trò cao nhất ≥ cấp của người thao tác → từ chối (`IAM-BR-028`)
  - Vai trò mới gán có cấp ≥ cấp của người thao tác → từ chối (`IAM-BR-028`)
  - Chọn từ hai đơn vị tổ chức trở lên → từ chối (`IAM-BR-026`)
  - OrgAdmin sửa người dùng ngoài tổ chức mình → từ chối (`IAM-BR-024`)
- Luật liên quan: `IAM-BR-024`, `IAM-BR-025`, `IAM-BR-026`, `IAM-BR-028`, `IAM-BR-029`

## IAM-UC-015 — Vô hiệu hoá (xoá mềm) người dùng `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Loại bỏ quyền truy cập của một tài khoản — **không xoá cứng** (`IAM-BR-027`)
- Điều kiện trước: Người dùng đích nằm trong phạm vi mình quản lý; cấp vai trò cao nhất của người thao tác cao hơn cấp cao nhất hiện tại của người dùng đích (`IAM-BR-028`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê hoặc tổ chức → chọn người dùng → vô hiệu hoá
2. Tài khoản chuyển trạng thái vô hiệu hoá, không đăng nhập được nữa; dữ liệu và lịch sử vẫn được giữ

**TenantAdmin:**

1. Chọn người dùng trong khách thuê mình (hoặc khách thuê con nếu có quyền mở rộng) → vô hiệu hoá
2. Kết quả tương tự

**OrgAdmin:**

1. Chọn người dùng trong tổ chức mình → vô hiệu hoá
2. Kết quả tương tự

- Luồng lỗi:
  - Người dùng đích có cấp vai trò cao nhất ≥ cấp của người thao tác → từ chối (`IAM-BR-028`)
  - OrgAdmin vô hiệu hoá người dùng ngoài tổ chức mình → từ chối (`IAM-BR-024`)
- Luật liên quan: `IAM-BR-024`, `IAM-BR-027`, `IAM-BR-028`, `IAM-BR-029`

## IAM-UC-016 — Tự động tạo quản trị khi tạo khách thuê / tổ chức (provisioning) `[REVIEW]`

- Actor: Hệ thống (kích hoạt khi tạo khách thuê hoặc tạo tổ chức mới)
- Mục tiêu: Đảm bảo khách thuê/tổ chức mới tạo luôn có ít nhất một tài khoản quản trị để vào dựng tiếp

- Luồng chính:
  1. Người vận hành tạo khách thuê mới, kèm thông tin tài khoản quản trị (tên đăng nhập, email, mật khẩu)
  2. Hệ thống tạo tài khoản **cấp Tenant**, gán vai trò TenantAdmin, cấp quyền vào site App
  3. Tương tự khi tạo tổ chức mới trong một khách thuê: hệ thống tạo tài khoản **cấp Org** gắn đúng tổ chức vừa tạo, gán vai trò OrgAdmin
- Luồng lỗi:
  - Thông tin tài khoản quản trị không hợp lệ (trống, quá dài) → báo lỗi, không tạo khách thuê/tổ chức
  - Khách thuê không tồn tại (khi tạo tổ chức) → báo lỗi
- Luật liên quan: `IAM-BR-020`, `IAM-BR-021`
