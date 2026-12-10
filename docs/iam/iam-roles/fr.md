---
kind: FR
module: IAM
feature: iam-roles
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-024 — Tạo vai trò nghiệp vụ `[REVIEW]`

- Để làm gì: Cho quản trị viên thêm vai trò mới cho đúng khách thuê/tổ chức mình quản lý, có thể bắt đầu từ bộ mẫu vai trò gợi ý. Admin phải mở đúng khách thuê/tổ chức trước. TenantAdmin tạo vai trò gắn vào khách thuê mình. OrgAdmin tạo vai trò gắn vào tổ chức mình. Hệ thống kiểm role governance: cấp vai trò mới phải thấp hơn cấp người thao tác
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-017`
- Luật đi kèm: `IAM-BR-030` (hai loại vai trò), `IAM-BR-032` (gắn một khách thuê/tổ chức), `IAM-BR-033` (role governance), `IAM-BR-037` (bộ mẫu), `IAM-BR-039` (CRUD)
- Priority: Must

## IAM-FR-025 — Xem danh sách vai trò `[REVIEW]`

- Để làm gì: Hiển thị tất cả vai trò hiện có trong phạm vi: tên, tên hiển thị, cấp, loại (hệ thống / nghiệp vụ), số permission, số policy. Admin phải mở đúng khách thuê/tổ chức trước. OrgAdmin chỉ thấy vai trò hệ thống và vai trò nghiệp vụ trong tổ chức mình — không thấy vai trò nghiệp vụ của tổ chức khác hay cấp Tenant
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-018`
- Luật đi kèm: `IAM-BR-030`, `IAM-BR-032`, `IAM-BR-039`
- Priority: Must

## IAM-FR-026 — Xem chi tiết vai trò `[REVIEW]`

- Để làm gì: Hiển thị thông tin đầy đủ: tên, cấp, loại, danh sách permission đã gán, danh sách policy đã gán
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-019`
- Luật đi kèm: `IAM-BR-039`
- Priority: Must

## IAM-FR-027 — Cập nhật vai trò nghiệp vụ `[REVIEW]`

- Để làm gì: Sửa tên hiển thị, cấp vai trò nghiệp vụ. Vai trò hệ thống không được sửa. Kiểm role governance trước khi sửa. OrgAdmin chỉ sửa vai trò trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-020`
- Luật đi kèm: `IAM-BR-031` (bất biến), `IAM-BR-033` (role governance), `IAM-BR-039`
- Priority: Must

## IAM-FR-028 — Xoá vai trò nghiệp vụ `[REVIEW]`

- Để làm gì: Loại bỏ vai trò không còn dùng. Vai trò hệ thống không được xoá. Kiểm role governance trước khi xoá. OrgAdmin chỉ xoá vai trò trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-021`
- Luật đi kèm: `IAM-BR-031`, `IAM-BR-033`, `IAM-BR-039`
- Priority: Must

## IAM-FR-029 — Gán permission cho vai trò `[REVIEW]`

- Để làm gì: Thêm một permission vào vai trò. Người thao tác chỉ gán được permission mà chính mình đang có — không leo thang quyền. Admin có toàn quyền nên gán được mọi permission
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-022`
- Luật đi kèm: `IAM-BR-031`, `IAM-BR-034`, `IAM-BR-035` (catalog), `IAM-BR-038` (không leo thang), `IAM-BR-039`
- Priority: Must

## IAM-FR-030 — Bỏ permission khỏi vai trò `[REVIEW]`

- Để làm gì: Loại bỏ permission đã gán khỏi vai trò. Vai trò hệ thống không được bỏ permission
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-022`
- Luật đi kèm: `IAM-BR-031`, `IAM-BR-039`
- Priority: Must

## IAM-FR-031 — Đặt toàn bộ permission cho vai trò `[REVIEW]`

- Để làm gì: Thay toàn bộ danh sách permission của vai trò bằng danh sách mới (gán và bỏ cùng lúc). Kiểm role governance + không leo thang
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-022`
- Luật đi kèm: `IAM-BR-033`, `IAM-BR-038`, `IAM-BR-039`
- Priority: Should

## IAM-FR-032 — Gán / bỏ policy cho vai trò `[REVIEW]`

- Để làm gì: Gắn hoặc gỡ chính sách phạm vi dữ liệu (policy, chọn từ danh sách chuẩn) khỏi vai trò. Vai trò hệ thống không được sửa. Khi gỡ, hệ thống chặn nếu việc gỡ khiến vai trò vượt rộng hơn phạm vi của người thao tác. OrgAdmin chỉ thao tác trên vai trò trong tổ chức mình
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-023`
- Luật đi kèm: `IAM-BR-031`, `IAM-BR-036`, `IAM-BR-038` (chặn nới rộng phạm vi), `IAM-BR-039`
- Priority: Must

## IAM-FR-033 — Xem danh mục quyền (permission catalog) `[REVIEW]`

- Để làm gì: Hiển thị toàn bộ permission có trong hệ thống, phân nhóm theo module: mã, nhóm, tên hiển thị. Phân biệt quyền cho site Platform và site App
- Ai dùng: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Use case: `IAM-UC-024`
- Luật đi kèm: `IAM-BR-035`, `IAM-BR-039`
- Priority: Must

## IAM-FR-034 — Xem quyền của tôi `[REVIEW]`

- Để làm gì: Trả danh sách permission mà người đang đăng nhập sở hữu (hợp nhất từ mọi vai trò). Dùng để ẩn/hiện chức năng trên giao diện. Admin nhận chỉ báo toàn quyền, không giới hạn phạm vi
- Ai dùng: Người đã đăng nhập (cả hai site)
- Use case: `IAM-UC-025`
- Luật đi kèm: `IAM-BR-031`, `IAM-BR-039`
- Priority: Must
