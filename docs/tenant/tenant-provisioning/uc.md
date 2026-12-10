---
kind: uc
module: TEN
feature: tenant-provisioning
status: draft
---

## Danh sách

| ID | Tên | Actor | Luật liên quan | Tag |
|---|---|---|---|---|
| `TEN-UC-001` | Mở tenant mới | Đội vận hành | `TEN-BR-001`, `002`, `004` | `[REVIEW]` |
| `TEN-UC-002` | Tự mở chi nhánh (tenant con) | Quản trị tenant | `TEN-BR-002`, `004`, `008`, `010` | `[REVIEW]` |

## TEN-UC-001 — Mở tenant mới `[REVIEW]`

- Actor: Đội vận hành (site Platform)
- Mục tiêu: Có tenant mới sẵn sàng dùng, có người vào quản lý ngay
- Điều kiện trước: —
- Luồng chính:
  1. Đội vận hành nhập mã, tên tenant (và tenant cha nếu tenant này là chi nhánh)
  2. Hệ thống tạo tenant kèm tài khoản quản trị đầu tiên của tenant đó
- Luồng lỗi: Mã trùng với tenant đã có → từ chối, báo mã đã dùng
- Luật liên quan: `TEN-BR-001`, `TEN-BR-002`, `TEN-BR-004`

## TEN-UC-002 — Tự mở chi nhánh (tenant con) `[REVIEW]`

- Actor: Quản trị tenant (ở tenant cha, không khoá)
- Mục tiêu: Có thêm một chi nhánh hoạt động độc lập trong nhánh của mình
- Điều kiện trước: Tenant của quản trị không đang khoá ghi / khoá hẳn
- Luồng chính:
  1. Quản trị tenant A nhập mã, tên chi nhánh X
  2. Hệ thống tạo tenant con X (cha = A) kèm tài khoản quản trị đầu tiên của X
- Luồng lỗi: Tenant A đang khoá ghi hoặc khoá hẳn → từ chối tạo
- Luật liên quan: `TEN-BR-002`, `TEN-BR-004`, `TEN-BR-008`, `TEN-BR-010`
