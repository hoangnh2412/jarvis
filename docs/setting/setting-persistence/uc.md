---
kind: UC
module: SET
feature: setting-persistence
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-UC-001 — Xem và sửa cấu hình chung (Platform) `[OK]`

- Actor: Đội vận hành (site Platform)
- Mục tiêu: Đặt giá trị áp cho toàn nền tảng (ví dụ: múi giờ mặc định, cấu hình email hệ thống)
- Điều kiện trước: Có quyền quản lý cài đặt Platform (`SET-BR-016`)
- Luồng chính:
  1. Đội vận hành vào màn Cài đặt ở site Platform
  2. Chọn một nhóm (ví dụ "Email", "Múi giờ")
  3. Hệ thống hiển thị form với các mục trong nhóm: giá trị đã lưu hoặc giá trị mặc định
  4. Đội vận hành sửa các mục cần thiết, nhấn Lưu
  5. Hệ thống kiểm tra giá trị, lưu tất cả mục trong nhóm
- Luồng lỗi:
  - Giá trị không hợp lệ theo kiểu (email sai định dạng, số ngoài phạm vi) → từ chối, báo lỗi
  - Mục chỉ đọc và người dùng không phải quản trị viên → không sửa được (`SET-BR-007`)
  - Mật khẩu để trống → từ chối, báo lỗi
- Luật liên quan: `SET-BR-001`, `SET-BR-002`, `SET-BR-004`, `SET-BR-006`, `SET-BR-007`, `SET-BR-016`

## SET-UC-002 — Xem và sửa cấu hình riêng tenant `[OK]`

- Actor: Admin tenant (site Tenant)
- Mục tiêu: Đặt giá trị riêng cho tenant của mình, không ảnh hưởng tenant khác và không ảnh hưởng cấu hình Platform
- Điều kiện trước: Đã đăng nhập, có quyền quản lý cài đặt tenant (`SET-BR-016`)
- Luồng chính:
  1. Admin tenant vào màn Cài đặt
  2. Chọn một nhóm
  3. Hệ thống hiển thị form: giá trị đã lưu của tenant, hoặc giá trị kế thừa từ Platform nếu chưa đặt (`SET-BR-015`)
  4. Admin sửa, nhấn Lưu
  5. Hệ thống kiểm tra và lưu — chỉ ảnh hưởng giá trị của tenant này
- Luồng lỗi: Giống `SET-UC-001`
- Luật liên quan: `SET-BR-001`, `SET-BR-002`, `SET-BR-004`, `SET-BR-006`, `SET-BR-007`, `SET-BR-011`, `SET-BR-015`, `SET-BR-016`

## SET-UC-005 — Xem và sửa cài đặt riêng tổ chức (Org) `[OK]`

- Actor: Người dùng Org có quyền quản lý cài đặt, hoặc admin tenant (quyền bao trùm — `SET-BR-016`)
- Mục tiêu: Đặt giá trị riêng cho tổ chức của mình, chỉ ảnh hưởng Org đó
- Điều kiện trước: Đã đăng nhập, thuộc một Org, có quyền quản lý cài đặt Org hoặc quyền cài đặt tenant (bao trùm)
- Luồng chính:
  1. Người dùng vào màn Cài đặt trong ngữ cảnh Org
  2. Chọn một nhóm
  3. Hệ thống hiển thị form: giá trị riêng Org nếu đã đặt, hoặc kế thừa từ tenant, hoặc từ Platform, hoặc mặc định (`SET-BR-015`)
  4. Người dùng sửa, nhấn Lưu
  5. Hệ thống kiểm tra và lưu — chỉ ảnh hưởng giá trị của Org này
- Luồng lỗi: Giống `SET-UC-001`
- Use case: Kế toán trưởng Chi nhánh B (thuộc Công ty A) đặt định dạng ngày riêng cho Chi nhánh B; các Org khác trong Công ty A không bị ảnh hưởng
- Luật liên quan: `SET-BR-001`, `SET-BR-002`, `SET-BR-004`, `SET-BR-006`, `SET-BR-007`, `SET-BR-014`, `SET-BR-015`, `SET-BR-016`
