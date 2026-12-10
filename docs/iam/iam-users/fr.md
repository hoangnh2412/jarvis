---
kind: FR
module: IAM
feature: iam-users
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-016 — Tạo người dùng `[REVIEW]`

- Để làm gì: Cho quản trị viên thêm tài khoản mới, chọn cấp phạm vi (Tenant hoặc Org) và gán một hoặc nhiều vai trò. Admin Platform phải mở đúng khách thuê/tổ chức trước. TenantAdmin tạo trong khách thuê mình (hoặc khách thuê con nếu có quyền). OrgAdmin chỉ tạo trong tổ chức mình. Hệ thống kiểm role governance trước khi tạo
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-011`
- Luật đi kèm: `IAM-BR-020` (cấp Tenant/Org), `IAM-BR-022` (Admin mở tenant/org), `IAM-BR-023` (TenantAdmin + mở rộng), `IAM-BR-024` (OrgAdmin chỉ org mình), `IAM-BR-025` (nhiều vai trò), `IAM-BR-028` (role governance), `IAM-BR-029` (CRUD)
- Priority: Must

## IAM-FR-017 — Xem danh sách người dùng `[REVIEW]`

- Để làm gì: Hiển thị danh sách tài khoản đúng trong phạm vi quản lý của người xem: tên đăng nhập, email, vai trò, trạng thái, phạm vi (Tenant/Org). Admin Platform phải mở đúng khách thuê/tổ chức trước. TenantAdmin thấy toàn bộ trong khách thuê (và khách thuê con nếu có quyền mở rộng). OrgAdmin chỉ thấy người trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-012`
- Luật đi kèm: `IAM-BR-022`, `IAM-BR-023`, `IAM-BR-024`, `IAM-BR-029`
- Priority: Must

## IAM-FR-018 — Xem chi tiết người dùng `[REVIEW]`

- Để làm gì: Hiển thị thông tin đầy đủ của một tài khoản: thông tin cá nhân (tên, email, SĐT, tên hiển thị), toàn bộ vai trò đã gán, phạm vi (Tenant / Org + tên tổ chức), đơn vị tổ chức. Người dùng đích phải nằm trong phạm vi quản lý của người xem
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-013`
- Luật đi kèm: `IAM-BR-025`, `IAM-BR-026`, `IAM-BR-029`
- Priority: Must

## IAM-FR-019 — Cập nhật thông tin người dùng `[REVIEW]`

- Để làm gì: Cho quản trị viên sửa thông tin tài khoản (email, SĐT, tên hiển thị, đơn vị tổ chức). Kiểm phạm vi quản lý và role governance trước khi sửa. OrgAdmin chỉ sửa người trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-014`
- Luật đi kèm: `IAM-BR-024` (OrgAdmin), `IAM-BR-026` (một đơn vị tổ chức), `IAM-BR-028` (role governance), `IAM-BR-029`
- Priority: Must

## IAM-FR-020 — Cập nhật vai trò của người dùng `[REVIEW]`

- Để làm gì: Cho quản trị viên gán thêm hoặc bỏ bớt vai trò của người dùng (một người có thể giữ nhiều vai trò). Mọi vai trò gán mới phải có cấp thấp hơn cấp của người thao tác. Quyền thực tế hợp nhất từ mọi vai trò đã gán
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-014`
- Luật đi kèm: `IAM-BR-025` (nhiều vai trò, quyền hợp nhất), `IAM-BR-028` (role governance), `IAM-BR-029`
- Priority: Must

## IAM-FR-021 — Vô hiệu hoá (xoá mềm) người dùng `[REVIEW]`

- Để làm gì: Loại bỏ quyền truy cập của tài khoản. Không xoá cứng dữ liệu — dữ liệu và lịch sử vẫn được giữ. Kiểm phạm vi quản lý và role governance trước khi vô hiệu hoá. OrgAdmin chỉ vô hiệu hoá người trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-015`
- Luật đi kèm: `IAM-BR-024` (OrgAdmin), `IAM-BR-027` (không xoá cứng), `IAM-BR-028` (role governance), `IAM-BR-029`
- Priority: Must

## IAM-FR-022 — Tự động tạo quản trị khách thuê (provisioning) `[REVIEW]`

- Để làm gì: Khi tạo khách thuê mới, hệ thống tự tạo tài khoản cấp Tenant, gán vai trò TenantAdmin và quyền vào site App
- Ai dùng: Hệ thống (kích hoạt bởi tạo khách thuê)
- Use case: `IAM-UC-016`
- Luật đi kèm: `IAM-BR-020`, `IAM-BR-021`
- Priority: Must

## IAM-FR-023 — Tự động tạo quản trị tổ chức (provisioning) `[REVIEW]`

- Để làm gì: Khi tạo tổ chức mới trong một khách thuê, hệ thống tự tạo tài khoản cấp Org gắn đúng tổ chức đó, gán vai trò OrgAdmin
- Ai dùng: Hệ thống (kích hoạt bởi tạo tổ chức)
- Use case: `IAM-UC-016`
- Luật đi kèm: `IAM-BR-020`, `IAM-BR-021`
- Priority: Must
