---
kind: UC
module: BPF
feature: bpf-core
---

# Use cases — bpf-core

## BPF-UC-001 — Xem hồ sơ doanh nghiệp `[REVIEW]`

- **Actor:** Người dùng có quyền xem hồ sơ
- **Mục tiêu:** Xem thông tin doanh nghiệp — MST, địa chỉ, ngân hàng, người đại diện pháp luật
- **Điều kiện trước:** Đã chọn đơn vị nghiệp vụ (Org hoặc Tenant) hoặc mở pháp nhân gắn vào đơn vị
- **Luồng chính:**
  1. Mở hồ sơ doanh nghiệp
  2. Xem 18 trường lõi + khối mở rộng (nếu có)
- **Luồng lỗi:** Hồ sơ chưa có → hiển thị trang rỗng, không lỗi
- **Luật:** `BPF-BR-001`

## BPF-UC-002 — Cập nhật hồ sơ doanh nghiệp `[REVIEW]`

- **Actor:** Người dùng có quyền sửa hồ sơ doanh nghiệp
- **Mục tiêu:** Điền/sửa thông tin doanh nghiệp để xuất hoá đơn, ký hợp đồng
- **Điều kiện trước:**
  - Đã chọn đơn vị, đơn vị không bị khoá ghi/hẳn
  - Phải có **quyền sửa hồ sơ doanh nghiệp** (quyền cụ thể do IAM định nghĩa)
- **Luồng chính:**
  1. Mở hồ sơ doanh nghiệp
  2. Sửa thông tin (MST, địa chỉ, ngân hàng, người đại diện…)
  3. Lưu — lần lưu đầu tiên tạo hồ sơ luôn (Org/Tenant 1:1)
- **Luồng lỗi:**
  - Không có quyền sửa → báo lỗi
  - Đơn vị khoá ghi/hẳn → chỉ xem, không sửa
  - MST trống → báo lỗi, không lưu
  - MST trùng hồ sơ khác trong Org → báo lỗi, không lưu
  - Trường vượt giới hạn ký tự → báo lỗi, không lưu
- **Luật:** `BPF-BR-001`, `BPF-BR-002`, `BPF-BR-006`
- **Minh hoạ:** Admin Cửa hàng 1 cập nhật MST, địa chỉ, ngân hàng để xuất hoá đơn.

## BPF-UC-003 — Tạo hồ sơ doanh nghiệp (pháp nhân) `[REVIEW]`

- **Actor:** Người quản lý cơ cấu tổ chức
- **Mục tiêu:** Tạo hồ sơ doanh nghiệp mới trong Org để gắn vào đơn vị — đây chính là tạo pháp nhân
- **Điều kiện trước:**
  - Đang ở Org
  - Phải có **quyền quản lý hồ sơ doanh nghiệp** (quyền cụ thể do IAM định nghĩa)
- **Luồng chính:**
  1. Chọn tạo hồ sơ doanh nghiệp mới
  2. Nhập MST (bắt buộc), tên, địa chỉ, ngân hàng, người đại diện…
  3. Hệ thống kiểm MST không trùng hồ sơ khác trong Org
  4. Lưu → hồ sơ tạo xong, sẵn sàng gắn vào đơn vị
- **Luồng lỗi:**
  - Không có quyền → báo lỗi
  - MST trống → báo lỗi
  - MST trùng hồ sơ khác trong Org (kể cả hồ sơ chính Org đang đăng nhập) → báo lỗi
  - Trường vượt giới hạn → báo lỗi
- **Luật:** `BPF-BR-001`, `BPF-BR-003`, `BPF-BR-006`
- **Minh hoạ:** Admin Tập đoàn ABC tạo pháp nhân "Chi nhánh Hà Nội" (MST 0123456789-001) rồi gắn vào đơn vị Chi nhánh HN trên cây cơ cấu.
