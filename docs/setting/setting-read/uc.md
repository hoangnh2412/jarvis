---
kind: UC
module: SET
feature: setting-read
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-UC-004 — Module đọc giá trị cài đặt khi chạy `[OK]`

- Actor: Module nghiệp vụ (ví dụ module Thông báo cần đọc cấu hình gửi email)
- Mục tiêu: Lấy giá trị cài đặt đúng theo phạm vi đang làm việc (Platform, tenant hoặc Org hiện tại), có kế thừa từ phạm vi trên
- Điều kiện trước: Mục cài đặt đã khai báo trong danh mục
- Luồng chính:
  1. Module gọi đọc giá trị theo mã
  2. Hệ thống tìm giá trị theo thứ tự kế thừa: Org → tenant → Platform → mặc định (`SET-BR-015`)
  3. Trả về giá trị đầu tiên tìm thấy (giải mã nếu là mục nhạy cảm)
- Luồng lỗi:
  - Không có giá trị ở bất kỳ phạm vi nào và không có giá trị mặc định → trả rỗng (module tự xử lý)
- Luật liên quan: `SET-BR-001`, `SET-BR-008`, `SET-BR-011`, `SET-BR-014`, `SET-BR-015`
