---
kind: UC
module: NUM
feature: num-template
version: "—"
status: Draft
---

# Use Cases — num-template (Quản lý mẫu số)

## 1. Danh mục tác nhân

| Actor | Tên | Mô tả | Loại |
|-------|-----|-------|------|
| Admin Org | Quản trị viên tổ chức | Người quản lý cấu hình của tổ chức trên site Tenant | Primary |
| Hệ thống | Numbering | Kiểm tra ràng buộc, lưu dữ liệu | System |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace BR |
|-------|-----|-------------|----------|----------|
| NUM-UC-001 | Quản lý mẫu số | Admin Org | Must | NUM-BR-001..006 |
| NUM-UC-002 | Xem và điều chỉnh chuỗi | Admin Org | Must | NUM-BR-007, NUM-BR-008 |

## 3. Đặc tả use case

### NUM-UC-001 — Quản lý mẫu số `[OK]`

- **Actor:** Admin Org
- **Mục đích:** Tạo, xem, sửa, vô hiệu hoá mẫu số cho tổ chức.
- **Tiền điều kiện:** Admin đã đăng nhập, đang làm việc trong một tổ chức.

**Luồng chính — Tạo mẫu số:**

1. Admin mở màn hình "Danh sách mẫu số".
2. Admin bấm "Tạo mới".
3. Hệ thống hiện form: khoá, format (hướng dẫn placeholder), chu kỳ reset, bước nhảy, bật/tắt lịch sử, mô tả.
4. Admin điền thông tin, bấm "Lưu".
5. Hệ thống kiểm tra khoá chưa trùng trong tổ chức → lưu → quay về danh sách.

**Luồng thay thế — Sửa:**

- Admin chọn mẫu trong danh sách → "Sửa" → đổi format/chu kỳ/step/history → "Lưu".
- Thay đổi chỉ áp dụng cho số cấp sau, không ảnh hưởng số đã cấp.

**Luồng thay thế — Vô hiệu hoá:**

- Admin chọn mẫu → "Vô hiệu hoá" → xác nhận.
- Mẫu đã vô hiệu hoá không cấp số được nhưng dữ liệu chuỗi và lịch sử vẫn còn.

**Ngoại lệ:**

- Khoá trùng trong tổ chức → hiện lỗi, không lưu.
- Format thiếu `{SEQ}` → hiện cảnh báo.

### NUM-UC-002 — Xem và điều chỉnh chuỗi `[OK]`

- **Actor:** Admin Org
- **Mục đích:** Xem trạng thái các chuỗi đang chạy của một mẫu số. Đặt lại counter khi cần (vd. chuyển đổi hệ thống).
- **Tiền điều kiện:** Mẫu số đã tồn tại.

**Luồng chính — Xem chuỗi:**

1. Admin mở chi tiết một mẫu số.
2. Hệ thống hiện bảng chuỗi: mỗi dòng = một bộ (chu kỳ, đơn vị) + counter hiện tại + lần cấp cuối.

**Luồng thay thế — Đặt lại counter:**

1. Admin chọn một chuỗi → "Đặt lại vị trí".
2. Admin nhập giá trị mới.
3. Hệ thống kiểm tra: giá trị mới ≥ counter hiện tại → lưu.
4. Nếu giá trị mới < counter → hiện cảnh báo "có thể trùng số", yêu cầu xác nhận rõ ràng.

**Use case:** Công ty A vừa chuyển từ phần mềm cũ sang. Đã có 500 hoá đơn. Admin vào mẫu `INVOICE`, chọn chuỗi Hà Nội năm 2026, đặt counter = 500. Lần cấp tiếp theo trả 501.
