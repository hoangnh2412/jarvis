---
kind: BR
module: ORG
feature: org-listing
---

# Business Rules — org-listing

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `ORG-BR-002` | Mỗi Org có **mã duy nhất trong cùng tenant** và một tên hiển thị. Mã không đổi sau khi tạo. | `[REVIEW]` |
| `ORG-BR-009` | **Ai làm gì ở đâu.** Site Platform: đội vận hành tạo, sửa thông tin, khoá Org ở mọi tenant. Site Tenant (khu quản lý): quản trị tenant tạo, sửa, khoá Org trong nhánh tenant mình. Site Tenant (khu làm việc Org): người dùng Org chỉ xem thông tin Org và cập nhật hồ sơ. | `[OK]` |
