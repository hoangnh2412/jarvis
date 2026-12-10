---
id: TEN-FR-003
kind: fr
module: TEN
feature: tenant-locking
status: draft
traces:
  refines:
    - TEN-UC-005
    - TEN-UC-006
  satisfies:
    - TEN-AC-015
    - TEN-AC-016
    - TEN-AC-017
    - TEN-AC-018
    - TEN-AC-019
    - TEN-AC-020
    - TEN-AC-021
    - TEN-AC-022
    - TEN-AC-023
    - TEN-AC-024
    - TEN-AC-025
---

## TEN-FR-003 — Khoá / mở khoá tenant `[REVIEW]`

- Để làm gì: Chuyển tenant sang trạng thái khoá ghi (chỉ xem) hoặc khoá hẳn (không đăng nhập được), hoặc gỡ khoá — áp dụng khi cần ngăn hoạt động tạm thời (ví dụ chậm thanh toán) mà không xoá dữ liệu.
- Ai dùng: Đội vận hành (mọi nhánh) · Quản trị tenant (chi nhánh con trong nhánh của mình)
- Use case: `TEN-UC-005` — Khoá tenant. `TEN-UC-006` — Mở khoá tenant.
- Luật đi kèm: `TEN-BR-005` (không xoá, 2 mức), `TEN-BR-006` (lan xuống con + Org, mức cao nhất thắng), `TEN-BR-007` (hiệu lực từ lần đăng nhập kế), `TEN-BR-014` (quản trị tenant tự khoá chi nhánh con)
