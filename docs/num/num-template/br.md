---
kind: BR
module: NUM
feature: num-template
version: "—"
status: Draft
---

# Business Rules — num-template (Quản lý mẫu số)

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm. Mục chưa có tag coi như `[REVIEW]`.

## 1. Mục đích & phạm vi

- Admin tổ chức (Org) tạo, sửa, xem và vô hiệu hoá **mẫu số** dùng cho phần mềm nghiệp vụ.
- Mỗi mẫu số quy định: chuỗi format, chu kỳ reset, bước nhảy, và bật/tắt ghi lịch sử.
- Admin cũng xem trạng thái chuỗi hiện tại (counter) và đặt lại vị trí khi cần (vd. chuyển đổi hệ thống).

## 2. Danh mục quy tắc

| ID | Luật | Tag |
|---|---|---|
| `NUM-BR-001` | **Mẫu số thuộc tổ chức.** Mỗi tổ chức (Org) tự tạo mẫu số riêng. Mẫu số của tổ chức này không ảnh hưởng tổ chức khác — không có mẫu chung kế thừa từ hệ thống hay từ khách thuê. Khách thuê không cần tổ chức cụ thể vẫn tạo được mẫu số riêng (mẫu cấp khách thuê). Use case: Công ty A tạo mẫu hoá đơn `HD-{YYYY}-{SEQ:5}`, Công ty B tạo mẫu `INV-{MM}/{YYYY}-{SEQ:4}` — hoàn toàn độc lập. | `[OK]` |
| `NUM-BR-002` | **Mỗi mẫu số có khoá duy nhất trong tổ chức.** Khoá (key) là tên định danh ngắn, vd. `INVOICE`, `CONTRACT`, `EMP`. Cùng tổ chức không tạo hai mẫu trùng khoá. Khác tổ chức thì khoá được trùng. | `[OK]` |
| `NUM-BR-003` | **Cấu trúc mẫu số.** Mỗi mẫu gồm: khoá (`INVOICE`), chuỗi format có placeholder (`HD-{YYYY}-{SEQ:5}`), chu kỳ reset (không / năm / quý / tháng), bước nhảy (mặc định 1), cờ bật/tắt lịch sử, và mô tả. | `[OK]` |
| `NUM-BR-004` | **Placeholder mặc định và tuỳ biến.** Placeholder mặc định: `{SEQ}` hoặc `{SEQ:N}` (số thứ tự, đệm N chữ số), `{YYYY}`, `{YY}`, `{MM}`, `{DD}`, `{QQ}` (quý). Ngoài ra, phần mềm gọi Numbering truyền thêm giá trị tuỳ ý (vd. mã chi nhánh) — Numbering điền vào format mà không cần biết giá trị nghĩa gì. Format có placeholder mà không có giá trị tương ứng → báo lỗi rõ ràng. Use case: Mẫu `{BRANCH}-{YYYY}-{SEQ:5}`, phần mềm truyền `BRANCH = "HN"` → kết quả `HN-2026-00001`. | `[OK]` |
| `NUM-BR-005` | **Sửa mẫu số không ảnh hưởng số đã cấp.** Đổi format hoặc chu kỳ reset chỉ áp dụng cho số cấp **sau** lần sửa. Số đã cấp trước đó giữ nguyên giá trị. | `[OK]` |
| `NUM-BR-006` | **Không xoá cứng mẫu số.** Mẫu không dùng nữa thì vô hiệu hoá (soft delete). Mẫu đã vô hiệu hoá không cấp số được nhưng dữ liệu chuỗi và lịch sử vẫn còn để tra cứu. | `[OK]` |
| `NUM-BR-007` | **Xem chuỗi hiện tại.** Admin xem danh sách chuỗi đang chạy của một mẫu số: mỗi dòng là một bộ (chu kỳ, đơn vị) kèm vị trí counter hiện tại và lần cấp cuối. Use case: Mẫu `INVOICE` có 3 chuỗi — Hà Nội tháng 12/2026 (counter = 42), Sài Gòn tháng 12/2026 (counter = 18), Hà Nội tháng 11/2026 (counter = 55, đã kết thúc). | `[OK]` |
| `NUM-BR-008` | **Điều chỉnh vị trí hiện tại (set counter).** Admin đặt lại counter của một chuỗi cụ thể. Dùng khi chuyển đổi hệ thống: khách đã có 500 hoá đơn → đặt counter = 500 → lần cấp tiếp theo trả 501. Mặc định không cho đặt giá trị nhỏ hơn vị trí hiện tại (tránh trùng số); muốn vượt qua phải xác nhận rõ ràng. Use case: Công ty A vừa chuyển từ phần mềm cũ sang. Admin vào màn hình quản lý mẫu `INVOICE`, chọn chuỗi Hà Nội năm 2026, đặt counter = 500. | `[OK]` |

## 3. Màn hình quản lý

| Màn hình | Mô tả | Ai dùng |
|----------|-------|---------|
| Danh sách mẫu số | Bảng hiển thị tất cả mẫu số của tổ chức: khoá, format, chu kỳ, trạng thái (hoạt động/vô hiệu), nút tạo mới | Admin Org |
| Tạo / sửa mẫu số | Form điền: khoá, format (có hướng dẫn placeholder), chu kỳ reset, bước nhảy, bật/tắt lịch sử, mô tả | Admin Org |
| Chi tiết mẫu số + chuỗi | Thông tin mẫu + bảng chuỗi đang chạy (chu kỳ, đơn vị, counter hiện tại, lần cấp cuối). Nút set counter trên mỗi chuỗi | Admin Org |

## 4. Nhật ký thay đổi

_(chưa có — tài liệu mới)_
