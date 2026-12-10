---
kind: FR
module: NUM
feature: num-generate
version: "—"
status: Draft
traces:
  refines: [NUM-UC-101]
---

# Functional Requirements — num-generate (Cấp số tuần tự)

## NUM-FR-101 — Cấp số mới `[OK]`

- Để làm gì: Phần mềm nghiệp vụ gọi Numbering để lấy số tuần tự tiếp theo. Trả về chuỗi đã format (vd. `HD-2026-00042`).
- Ai dùng: Phần mềm nghiệp vụ (gọi qua code hoặc API)
- Use case: `NUM-UC-101`
- Luật đi kèm: `NUM-BR-101` (một đầu vào), `NUM-BR-103` (duy nhất), `NUM-BR-104` (không nhảy)
- Đầu vào: khoá mẫu số (bắt buộc), đơn vị tách dãy (tuỳ chọn), thông tin đi kèm (tuỳ chọn, dạng key-value).
- Đầu ra: chuỗi đã format + counter.

## NUM-FR-102 — Format theo placeholder `[OK]`

- Để làm gì: Numbering điền giá trị vào placeholder trong format mẫu → tạo chuỗi kết quả.
- Ai dùng: Hệ thống (tự động khi cấp số)
- Use case: `NUM-UC-101`
- Luật đi kèm: `NUM-BR-004` (placeholder mặc định: `{SEQ}`, `{SEQ:N}`, `{YYYY}`, `{YY}`, `{MM}`, `{DD}`, `{QQ}`; tuỳ biến: lấy từ thông tin đi kèm)
- Format có placeholder mà không có giá trị → lỗi rõ ràng "Thiếu giá trị cho placeholder {X}".
- `{SEQ:N}` đệm bằng số 0 cho đủ N chữ số (vd. `{SEQ:5}` với counter 42 → `00042`).

## NUM-FR-103 — Tách dãy theo đơn vị `[OK]`

- Để làm gì: Cùng mẫu số, tách dãy counter riêng theo đơn vị (chi nhánh, phòng ban). Mỗi đơn vị giữ dãy độc lập.
- Ai dùng: Phần mềm nghiệp vụ (truyền mã đơn vị khi gọi)
- Use case: `NUM-UC-101`
- Luật đi kèm: `NUM-BR-102`
- Không truyền đơn vị → dùng dãy chung (không tách).
- Numbering không biết đơn vị là gì (chi nhánh, phòng ban, kho…) — chỉ nhận mã chuỗi do phần mềm truyền.

## NUM-FR-104 — Reset theo chu kỳ `[OK]`

- Để làm gì: Sang chu kỳ mới (năm / quý / tháng), dãy số bắt đầu lại từ 1.
- Ai dùng: Hệ thống (tự động khi phát hiện chu kỳ mới)
- Use case: `NUM-UC-101`
- Luật đi kèm: `NUM-BR-106`
- Thời điểm chuyển chu kỳ tính theo múi giờ của khách thuê (cấu hình trong module Cài đặt). Chưa cấu hình → UTC.
- Mẫu không cấu hình reset → dãy liên tục mãi.

## NUM-FR-105 — Mở rộng logic qua hook `[OK]`

- Để làm gì: Phần mềm nghiệp vụ gắn thêm điều kiện kiểm tra khi cấp số — ví dụ ngày hoá đơn phải tăng dần. Điều kiện chạy cùng lúc với tăng counter, không có kẽ hở.
- Ai dùng: Phần mềm nghiệp vụ (đăng ký qua code, không phải UI)
- Use case: `NUM-UC-101`
- Luật đi kèm: `NUM-BR-108`
- Hook khai báo hai loại:
  - **Điều kiện (guard):** so sánh trạng thái lưu trên chuỗi với giá trị phần mềm truyền vào. Không thoả → từ chối cấp số.
  - **Cập nhật trạng thái:** sau khi cấp số, lưu giá trị mới vào chuỗi (vd. ngày hoá đơn cuối).
- Không có hook đăng ký → cấp số bình thường, không kiểm tra gì thêm.
