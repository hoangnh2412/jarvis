---
id: TEN-UC-007
kind: uc
module: TEN
feature: tenant-context-switch
status: draft
traces:
  implements:
    - TEN-FR-004
---

# TEN-UC-007 — Chuyển sang làm việc ở tenant con / Org của tenant con `[OK]`

- Actor: Người dùng có vai trò mang quyền "chuyển tenant" và/hoặc "chuyển org"
- Mục tiêu: Xử lý nghiệp vụ của chi nhánh con hoặc Org thuộc chi nhánh con mà không cần tài khoản riêng ở đó
- Điều kiện trước: Đã đăng nhập ở tenant gốc (JWT mang tenant/Org gốc)
- Luồng chính:
  1. Người dùng chọn một tenant con trên switcher (cần quyền "chuyển tenant")
  2. Người dùng chọn một Org thuộc tenant con đó (cần quyền "chuyển org")
  3. Làm việc với đúng vai trò mình có ở tenant gốc; không cần tài khoản riêng ở tenant con
- Luồng lỗi:
  - Không có quyền "chuyển tenant" → switcher không hiện tenant con nào, chỉ thấy tenant gốc
  - Không có quyền "chuyển org" → không chọn được Org nào khác ngoài Org trong JWT, kể cả Org cùng tenant gốc
  - Chọn tenant không thuộc cây tenant con của mình → từ chối
- Luật liên quan: `TEN-BR-009`
