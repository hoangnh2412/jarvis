---
kind: br
module: TEN
feature: tenant-locking
status: draft
---

## Luật nghiệp vụ

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `TEN-BR-005` | **Không xoá** tenant. Chỉ khoá hai mức: *khoá ghi* — người dùng trong tenant đăng nhập được, chỉ xem; *khoá hẳn* — không đăng nhập được. | `[OK]` |
| `TEN-BR-006` | Khoá tenant **lan xuống mọi tenant con và mọi Org** bên trong. Mức khoá thật của một tenant = mức cao nhất trên chuỗi từ tenant gốc xuống nó. Mở khoá cha thì con trở về mức riêng của con. Luật khoá riêng của Org (không xoá, 2 mức, ưu tiên mức cao hơn khi so với tenant chứa nó): xem `ORG-BR-001` (module Organization). | `[OK]` |
| `TEN-BR-007` | Khoá có hiệu lực ở lần **đăng nhập hoặc làm mới phiên kế tiếp**; phiên đang mở không bị ngắt ngay. | `[OK]` |
| `TEN-BR-014` | **Quản trị tenant tự khoá** (ghi hoặc hẳn) các **tenant con trong nhánh của mình** — đối xứng với quyền tự tạo (`TEN-BR-010`). Đội vận hành (site Platform) khoá được ở **mọi** nhánh. | `[OK]` |
