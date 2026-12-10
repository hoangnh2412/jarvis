---
kind: TC
module: NUM
feature: num-template
version: "—"
status: Draft
traces:
  tests:
    - NUM-AC-001
    - NUM-AC-002
    - NUM-AC-003
    - NUM-AC-004
    - NUM-AC-005
    - NUM-AC-006
    - NUM-AC-007
    - NUM-AC-008
    - NUM-AC-009
    - NUM-AC-010
    - NUM-AC-011
---

# Test Cases — num-template (Quản lý mẫu số)

## 1. Mục đích

Test case cho [num-template/ac.md](ac.md), trace qua [num-template/fr.md](fr.md).

## 2. Danh mục test case

| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
|-------|----|-------|-------------------|-------|------|----------|--------------|------------|
| NUM-TC-001 | NUM-AC-001 | Tạo mẫu số thành công | Mẫu lưu, hiện trong danh sách | API | Happy | Must | `autotest/#NUM-TC-001` | 🔴 |
| NUM-TC-002 | NUM-AC-002 | Tạo mẫu trùng khoá | 409 Conflict, không tạo | API | Negative | Must | `autotest/#NUM-TC-002` | 🔴 |
| NUM-TC-003 | NUM-AC-001 | Tạo mẫu thiếu khoá | 400, validation error | API | Negative | Must | `autotest/#NUM-TC-003` | 🔴 |
| NUM-TC-004 | NUM-AC-001 | Tạo mẫu thiếu format | 400, validation error | API | Negative | Must | `autotest/#NUM-TC-004` | 🔴 |
| NUM-TC-005 | NUM-AC-003 | Danh sách phân trang | Trả đúng page size, tổng count | API | Happy | Must | `autotest/#NUM-TC-005` | 🔴 |
| NUM-TC-006 | NUM-AC-003 | Danh sách tìm kiếm theo khoá | Chỉ trả mẫu có khoá khớp | API | Happy | Should | `autotest/#NUM-TC-006` | 🔴 |
| NUM-TC-007 | NUM-AC-004 | Chi tiết mẫu kèm chuỗi | Trả thông tin mẫu + bảng chuỗi | API | Happy | Must | `autotest/#NUM-TC-007` | 🔴 |
| NUM-TC-008 | NUM-AC-005 | Sửa format | Mẫu cập nhật, số cũ không đổi | API | Happy | Must | `autotest/#NUM-TC-008` | 🔴 |
| NUM-TC-009 | NUM-AC-006 | Sửa khoá bị chặn | 400 hoặc field read-only | API | Negative | Must | `autotest/#NUM-TC-009` | 🔴 |
| NUM-TC-010 | NUM-AC-007 | Vô hiệu hoá mẫu | Trạng thái chuyển vô hiệu hoá | API | Happy | Must | `autotest/#NUM-TC-010` | 🔴 |
| NUM-TC-011 | NUM-AC-008 | Cấp số từ mẫu vô hiệu hoá | Lỗi, không cấp số | API | Negative | Must | `autotest/#NUM-TC-011` | 🔴 |
| NUM-TC-012 | NUM-AC-009 | Xem chuỗi nhiều chu kỳ + đơn vị | Bảng có đủ dòng, counter đúng | API | Happy | Must | `autotest/#NUM-TC-012` | 🔴 |
| NUM-TC-013 | NUM-AC-010 | Set counter ≥ hiện tại | Chấp nhận, counter cập nhật | API | Happy | Must | `autotest/#NUM-TC-013` | 🔴 |
| NUM-TC-014 | NUM-AC-011 | Set counter < hiện tại không force | Từ chối | API | Negative | Must | `autotest/#NUM-TC-014` | 🔴 |
| NUM-TC-015 | NUM-AC-011 | Set counter < hiện tại có force | Chấp nhận | API | Happy | Must | `autotest/#NUM-TC-015` | 🔴 |
| NUM-TC-016 | NUM-AC-001 | UI: form tạo mẫu hiển thị đúng | Có đủ field, placeholder hướng dẫn | UI | Happy | Should | `autotest/#NUM-TC-016` | 🔴 |
| NUM-TC-017 | NUM-AC-004 | UI: chi tiết mẫu hiển thị chuỗi | Bảng chuỗi render, counter đúng | UI | Happy | Should | `autotest/#NUM-TC-017` | 🔴 |
