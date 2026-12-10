---
kind: uc
module: TEN
feature: tenant-locking
status: draft
---

## TEN-UC-005 — Khoá tenant (ghi / hẳn) `[REVIEW]`

- Actor: Quản trị tenant (chỉ khoá được chi nhánh con trong nhánh mình) · Đội vận hành (khoá được ở mọi nhánh)
- Mục tiêu: Ngăn tenant tiếp tục ghi dữ liệu (khoá ghi) hoặc ngăn đăng nhập hẳn (khoá hẳn) — ví dụ khi chậm thanh toán
- Điều kiện trước: —
- Luồng chính:
  1. Actor chọn tenant, chọn mức khoá (ghi hoặc hẳn)
  2. Hệ thống áp mức khoá; mọi tenant con và Org bên trong tenant đó khoá theo
  3. Người dùng trong phạm vi bị khoá: khoá ghi → vẫn đăng nhập, chỉ xem; khoá hẳn → không đăng nhập được — có hiệu lực từ lần đăng nhập/làm mới phiên kế tiếp
- Luồng lỗi: Quản trị tenant chọn khoá một tenant **không phải** chi nhánh con của mình → từ chối
- Luật liên quan: `TEN-BR-005`, `TEN-BR-006`, `TEN-BR-007`, `TEN-BR-014`

## TEN-UC-006 — Mở khoá tenant `[REVIEW]`

- Actor: Quản trị tenant (chỉ mở khoá được chi nhánh con trong nhánh mình) · Đội vận hành (mọi nhánh)
- Mục tiêu: Tenant hoạt động lại bình thường sau khi đã xử lý lý do bị khoá
- Điều kiện trước: Tenant đang ở một trong hai mức khoá
- Luồng chính:
  1. Actor chọn tenant, gỡ mức khoá
  2. Tenant con bên trong (nếu tự nó không khoá riêng) trở về trạng thái không khoá; có hiệu lực từ lần đăng nhập/làm mới phiên kế tiếp
- Luồng lỗi: Tenant con tự khoá riêng (độc lập với tenant cha) → mở khoá tenant cha không ảnh hưởng, tenant con vẫn khoá theo mức riêng của nó
- Luật liên quan: `TEN-BR-007`, `TEN-BR-014`
