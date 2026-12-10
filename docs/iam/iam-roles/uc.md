---
kind: UC
module: IAM
feature: iam-roles
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-UC-017 — Tạo vai trò nghiệp vụ `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Thêm vai trò mới cho đúng khách thuê hoặc tổ chức mình đang quản lý
- Điều kiện trước: Đã đăng nhập, có quyền quản lý vai trò; cấp vai trò mới phải thấp hơn cấp cao nhất của người thao tác (`IAM-BR-033`)

### Luồng theo vai

**Admin Platform:**

1. Mở đúng khách thuê hoặc tổ chức muốn tạo vai trò — Admin không có danh sách vai trò gộp toàn hệ thống
2. Chọn tạo vai trò mới → hệ thống gợi ý bộ mẫu vai trò phù hợp (`IAM-BR-037`), hoặc chọn tự định nghĩa
3. Nếu chọn mẫu: hệ thống điền sẵn tên, permission, policy gợi ý từ mẫu — vẫn chỉnh sửa được
4. Nhập/sửa tên vai trò, tên hiển thị, cấp
5. Hệ thống kiểm role governance → tạo vai trò, gắn vào khách thuê/tổ chức đang mở (`IAM-BR-032`)

**TenantAdmin:**

1. Chọn tạo vai trò mới → hệ thống gợi ý bộ mẫu hoặc tự định nghĩa
2. Nếu chọn mẫu: điền sẵn từ mẫu — vẫn chỉnh sửa được
3. Nhập/sửa tên vai trò, tên hiển thị, cấp
4. Hệ thống kiểm role governance → tạo vai trò, gắn vào **khách thuê** của TenantAdmin (`IAM-BR-032`)

**OrgAdmin:**

1. Chọn tạo vai trò mới → hệ thống gợi ý bộ mẫu hoặc tự định nghĩa
2. Nếu chọn mẫu: điền sẵn từ mẫu — vẫn chỉnh sửa được
3. Nhập/sửa tên vai trò, tên hiển thị, cấp
4. Hệ thống kiểm role governance → tạo vai trò, gắn vào **tổ chức** của OrgAdmin (`IAM-BR-032`)

- Luồng lỗi:
  - Cấp vai trò mới ≥ cấp của người thao tác → từ chối (`IAM-BR-033`)
  - Tên vai trò trùng trong cùng phạm vi (cùng tenant hoặc cùng org) → thông báo lỗi
- Luật liên quan: `IAM-BR-030`, `IAM-BR-032`, `IAM-BR-033`, `IAM-BR-037`, `IAM-BR-039`

## IAM-UC-018 — Xem danh sách vai trò `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Xem tất cả vai trò hiện có (hệ thống + nghiệp vụ) trong phạm vi mình quản lý

### Luồng theo vai

**Admin Platform:**

1. Mở đúng khách thuê hoặc tổ chức muốn xem trước — không có danh sách gộp toàn hệ thống
2. Thấy danh sách vai trò trong phạm vi đã chọn: gồm 3 vai trò hệ thống (Admin, TenantAdmin, OrgAdmin) và các vai trò nghiệp vụ đã tạo

**TenantAdmin:**

1. Mở trang danh sách vai trò → thấy 3 vai trò hệ thống và toàn bộ vai trò nghiệp vụ trong khách thuê của mình

**OrgAdmin:**

1. Mở trang danh sách vai trò → thấy 3 vai trò hệ thống và vai trò nghiệp vụ trong tổ chức của mình
2. Không thấy vai trò nghiệp vụ của tổ chức khác hay vai trò nghiệp vụ cấp Tenant

- Hiển thị: tên vai trò, tên hiển thị, cấp, loại (hệ thống / nghiệp vụ), số permission, số policy
- Luật liên quan: `IAM-BR-030`, `IAM-BR-032`, `IAM-BR-039`

## IAM-UC-019 — Xem chi tiết vai trò `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Xem thông tin đầy đủ của vai trò: tên, cấp, loại, danh sách permission đã gán, danh sách policy đã gán
- Luồng chính:
  1. Chọn vai trò từ danh sách
  2. Thấy chi tiết: thông tin vai trò + danh sách permission + danh sách policy
- Luật liên quan: `IAM-BR-039`

## IAM-UC-020 — Cập nhật vai trò nghiệp vụ `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Sửa tên hiển thị hoặc cấp của vai trò nghiệp vụ
- Điều kiện trước: Vai trò không phải System Role (`IAM-BR-031`); cấp vai trò đích thấp hơn cấp người thao tác (`IAM-BR-033`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê/tổ chức → mở chi tiết vai trò nghiệp vụ → sửa thông tin → lưu
2. Hệ thống kiểm role governance → cập nhật

**TenantAdmin:**

1. Mở chi tiết vai trò nghiệp vụ trong khách thuê mình → sửa thông tin → lưu
2. Hệ thống kiểm role governance → cập nhật

**OrgAdmin:**

1. Mở chi tiết vai trò nghiệp vụ trong tổ chức mình → sửa thông tin → lưu
2. Hệ thống kiểm role governance → cập nhật

- Luồng lỗi:
  - Vai trò hệ thống → từ chối (`IAM-BR-031`)
  - Cấp mới ≥ cấp người thao tác → từ chối (`IAM-BR-033`)
  - OrgAdmin sửa vai trò ngoài tổ chức mình → từ chối
- Luật liên quan: `IAM-BR-031`, `IAM-BR-033`, `IAM-BR-039`

## IAM-UC-021 — Xoá vai trò nghiệp vụ `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Loại bỏ vai trò không còn dùng
- Điều kiện trước: Vai trò không phải System Role (`IAM-BR-031`); cấp thấp hơn cấp người thao tác (`IAM-BR-033`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê/tổ chức → chọn vai trò nghiệp vụ → xoá
2. Vai trò bị loại khỏi danh sách; người dùng đang gán vai trò này cần gán vai trò khác

**TenantAdmin:**

1. Chọn vai trò nghiệp vụ trong khách thuê mình → xoá
2. Kết quả tương tự

**OrgAdmin:**

1. Chọn vai trò nghiệp vụ trong tổ chức mình → xoá
2. Kết quả tương tự

- Luồng lỗi:
  - Vai trò hệ thống → từ chối (`IAM-BR-031`)
  - Cấp vai trò ≥ cấp người thao tác → từ chối (`IAM-BR-033`)
  - OrgAdmin xoá vai trò ngoài tổ chức mình → từ chối
- Luật liên quan: `IAM-BR-031`, `IAM-BR-033`, `IAM-BR-039`

## IAM-UC-022 — Gán / bỏ permission cho vai trò `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Thêm hoặc bỏ quyền (permission) khỏi vai trò để xác định hành động được phép
- Điều kiện trước: Vai trò không phải System Role (`IAM-BR-031`); permission thao tác phải nằm trong tập permission mà người thao tác đang có (`IAM-BR-038`)

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê/tổ chức → mở chi tiết vai trò → chọn permission từ danh mục → gán hoặc bỏ
2. Admin có toàn quyền nên gán được mọi permission trong catalog

**TenantAdmin:**

1. Mở chi tiết vai trò trong khách thuê mình → chọn permission từ danh mục → gán hoặc bỏ
2. Chỉ gán được permission mà TenantAdmin đang có — không leo thang quyền

**OrgAdmin:**

1. Mở chi tiết vai trò trong tổ chức mình → chọn permission từ danh mục → gán hoặc bỏ
2. Chỉ gán được permission mà OrgAdmin đang có — không leo thang quyền

- Luồng lỗi:
  - Permission không thuộc tập quyền của người thao tác → từ chối (`IAM-BR-038`)
  - Permission không có trong danh mục → từ chối (`IAM-BR-035`)
  - Vai trò hệ thống → từ chối (`IAM-BR-031`)
- Luật liên quan: `IAM-BR-031`, `IAM-BR-034`, `IAM-BR-035`, `IAM-BR-038`, `IAM-BR-039`

## IAM-UC-023 — Gán / bỏ policy cho vai trò `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Gắn hoặc gỡ chính sách phạm vi dữ liệu (policy) khỏi vai trò, chọn từ danh sách chính sách chuẩn (xem `iam-data-scope`)
- Điều kiện trước: Vai trò không phải System Role (`IAM-BR-031`); policy thao tác phải nằm trong tập policy mà người thao tác đang có

### Luồng theo vai

**Admin Platform:**

1. Đã mở đúng khách thuê/tổ chức → mở chi tiết vai trò → chọn policy từ danh sách chuẩn → gán hoặc bỏ
2. Admin không gắn chính sách phạm vi dữ liệu nào (`IAM-BR-031`), nên khi bỏ policy khỏi vai trò không bị giới hạn bởi phạm vi mình

**TenantAdmin:**

1. Mở chi tiết vai trò trong khách thuê mình → chọn policy → gán hoặc bỏ
2. Khi bỏ policy, hệ thống kiểm: nếu việc bỏ khiến phạm vi vai trò vượt rộng hơn phạm vi của TenantAdmin → từ chối

**OrgAdmin:**

1. Mở chi tiết vai trò trong tổ chức mình → chọn policy → gán hoặc bỏ
2. Khi bỏ policy, hệ thống kiểm: nếu việc bỏ khiến phạm vi vai trò vượt rộng hơn phạm vi của OrgAdmin → từ chối

- Luồng lỗi:
  - Policy không thuộc tập phạm vi của người thao tác → từ chối
  - Bỏ policy khiến phạm vi của vai trò vượt rộng hơn phạm vi của người thao tác → từ chối (`IAM-BR-038`)
  - Vai trò hệ thống → từ chối (`IAM-BR-031`)
- Luật liên quan: `IAM-BR-031`, `IAM-BR-036`, `IAM-BR-038`, `IAM-BR-039`

## IAM-UC-024 — Xem danh mục quyền (permission catalog) `[REVIEW]`

- Actor: Quản trị viên (Admin Platform / TenantAdmin / OrgAdmin)
- Mục tiêu: Biết có những quyền nào trong hệ thống để gán cho vai trò
- Luồng chính:
  1. Mở trang danh mục quyền
  2. Thấy danh sách permission: mã, nhóm (module), tên hiển thị — phân biệt rõ quyền dùng cho site Platform và quyền dùng cho site App
- Luật liên quan: `IAM-BR-035`, `IAM-BR-039`

## IAM-UC-025 — Xem quyền của tôi `[REVIEW]`

- Actor: Người đã đăng nhập (cả hai site)
- Mục tiêu: Biết mình có những quyền gì, để ẩn/hiện chức năng trên giao diện
- Luồng chính:
  1. Gọi xem quyền của tôi
  2. Nhận danh sách permission đang có — hợp nhất từ mọi vai trò đã gán (`IAM-BR-025`)
  3. Nếu là Admin: nhận chỉ báo toàn quyền, không bị giới hạn phạm vi dữ liệu (`IAM-BR-031`)
- Luật liên quan: `IAM-BR-025` (iam-users), `IAM-BR-031`, `IAM-BR-039`
