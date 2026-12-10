---
kind: UC
module: OST
feature: ost-unit-crud
---

# Quản lý đơn vị tổ chức — Use case

## OST-UC-001 — Tạo đơn vị

- Actor: Quản trị Org
- Mục tiêu: Thêm một đơn vị mới (phòng ban) vào cây cơ cấu của Org
- Điều kiện trước: Org tồn tại, không khoá; đã có ít nhất một loại đơn vị trong danh mục
- Luồng chính:
  1. Quản trị nhập mã, tên, chọn loại đơn vị (phòng, ban, nhóm…)
  2. Chọn đơn vị cha (nếu không chọn → đơn vị gốc)
  3. Chọn pháp nhân gắn kèm (tuỳ chọn)
  4. Hệ thống tạo đơn vị, đặt vào đúng vị trí trên cây
- Luồng lỗi:
  - Mã trùng với đơn vị khác cùng Org → từ chối, báo mã đã dùng
  - Pháp nhân đã vô hiệu → từ chối
- Luật liên quan: `OST-BR-001`, `OST-BR-002`, `OST-BR-003`, `OST-BR-004`

## OST-UC-002 — Sửa đơn vị

- Actor: Quản trị Org
- Mục tiêu: Cập nhật thông tin đơn vị (mã, tên, loại, pháp nhân gắn kèm)
- Điều kiện trước: Đơn vị tồn tại
- Luồng chính:
  1. Quản trị chọn đơn vị trên cây, sửa thông tin
  2. Hệ thống cập nhật; nếu đổi mã thì cập nhật đường dẫn của đơn vị và con cháu
- Luồng lỗi:
  - Mã mới trùng đơn vị khác cùng Org → từ chối
  - Pháp nhân đã vô hiệu → từ chối
- Luật liên quan: `OST-BR-002`, `OST-BR-004`

## OST-UC-003 — Di chuyển đơn vị

- Actor: Quản trị Org
- Mục tiêu: Đổi đơn vị cha — ví dụ sáp nhập phòng ban hoặc tái cơ cấu
- Điều kiện trước: Đơn vị tồn tại, cùng Org với cha mới
- Luồng chính:
  1. Quản trị kéo đơn vị sang dưới đơn vị cha mới (hoặc lên gốc)
  2. Hệ thống cập nhật cây và đường dẫn của đơn vị cùng toàn bộ con cháu
- Luồng lỗi:
  - Cha mới là con/cháu của chính đơn vị đang di chuyển → từ chối (tạo vòng)
  - Cha mới đã vô hiệu → từ chối
- Luật liên quan: `OST-BR-005`
