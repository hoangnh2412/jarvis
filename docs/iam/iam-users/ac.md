---
kind: AC
module: IAM
feature: iam-users
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-016 — Tạo người dùng

### IAM-AC-044 — TenantAdmin tạo người dùng cấp Tenant thành công `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-020`, `IAM-BR-023`, `IAM-BR-029`

```gherkin
Given TenantAdmin của khách thuê T1 đăng nhập
When tạo người dùng mới chọn cấp Tenant (không gán tổ chức)
Then tài khoản được tạo thành công
And người dùng mới thuộc khách thuê T1, không gắn tổ chức nào
```

### IAM-AC-045 — TenantAdmin tạo người dùng cấp Org — chọn tổ chức trong tenant `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-020`, `IAM-BR-023`, `IAM-BR-029`

```gherkin
Given TenantAdmin của khách thuê T1 đăng nhập, T1 có tổ chức O1 và O2
When tạo người dùng mới chọn cấp Org, chọn tổ chức O1
Then tài khoản được tạo thành công
And người dùng mới thuộc khách thuê T1, gắn đúng tổ chức O1
```

### IAM-AC-046 — OrgAdmin tạo người dùng cấp Org thành công `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-020`, `IAM-BR-024`, `IAM-BR-028`, `IAM-BR-029`

```gherkin
Given OrgAdmin của tổ chức O1 đăng nhập, có cấp vai trò 800
When tạo người dùng mới cấp Org trong O1, gán vai trò cấp 100 (Employee)
Then tài khoản được tạo thành công
And người dùng mới thuộc đúng tổ chức O1
```

### IAM-AC-047 — Tạo người dùng trùng tên đăng nhập `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-029`

```gherkin
Given đã có người dùng "admin01" trong cùng khách thuê
When tạo người dùng mới với tên đăng nhập "admin01"
Then thông báo lỗi tên đăng nhập đã tồn tại
```

### IAM-AC-048 — Tạo người dùng với vai trò cấp cao hơn hoặc ngang mình → từ chối `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-028`

```gherkin
Given quản trị viên có cấp vai trò cao nhất là 800
When tạo người dùng mới và gán vai trò cấp 900 (TenantAdmin)
Then hệ thống từ chối
And thông báo không đủ quyền — vai trò gán phải có cấp thấp hơn cấp người thao tác
```

### IAM-AC-049 — OrgAdmin tạo người dùng ngoài tổ chức hoặc cấp Tenant → từ chối `[REVIEW]`

- FR: `IAM-FR-016` · BR: `IAM-BR-024`

```gherkin
Given OrgAdmin thuộc tổ chức O1

When tạo người dùng mới cấp Org, chọn tổ chức O2 (khác O1)
Then hệ thống từ chối — OrgAdmin chỉ tạo người dùng trong tổ chức mình

When tạo người dùng mới cấp Tenant (không gắn tổ chức)
Then hệ thống từ chối — OrgAdmin không được tạo người dùng cấp Tenant
```

## IAM-FR-017 — Xem danh sách người dùng

### IAM-AC-050 — Admin Platform phải mở đúng khách thuê/tổ chức trước khi xem danh sách `[REVIEW]`

- FR: `IAM-FR-017` · BR: `IAM-BR-022`

```gherkin
Given người vận hành (Admin) đăng nhập site Platform, chưa chọn khách thuê hoặc tổ chức nào
When mở màn quản lý người dùng
Then hệ thống yêu cầu chọn đúng một khách thuê hoặc tổ chức trước
And không hiển thị danh sách gộp người dùng của mọi khách thuê
```

### IAM-AC-051 — TenantAdmin xem danh sách — chưa có quyền mở rộng thì không thấy khách thuê con `[REVIEW]`

- FR: `IAM-FR-017` · BR: `IAM-BR-023`

```gherkin
Given TenantAdmin của khách thuê T1 (có khách thuê con T1a), chưa được cấp quyền mở rộng
When mở danh sách người dùng
Then danh sách chứa người dùng cấp Tenant của T1 và người dùng ở mọi tổ chức trong T1
And không chứa người dùng thuộc khách thuê con T1a
```

### IAM-AC-052 — TenantAdmin có quyền mở rộng — thấy người dùng ở khách thuê con `[REVIEW]`

- FR: `IAM-FR-017` · BR: `IAM-BR-023`

```gherkin
Given TenantAdmin của khách thuê T1 đã được cấp quyền quản lý người dùng khách thuê con
When mở danh sách người dùng
Then danh sách chứa thêm người dùng thuộc khách thuê con T1a và các tổ chức trong T1a
```

### IAM-AC-053 — OrgAdmin xem danh sách — chỉ thấy người dùng tổ chức mình `[REVIEW]`

- FR: `IAM-FR-017` · BR: `IAM-BR-024`

```gherkin
Given OrgAdmin thuộc tổ chức O1, khách thuê T1 còn có tổ chức O2
When mở danh sách người dùng
Then danh sách chỉ chứa người dùng thuộc O1
And không chứa người dùng thuộc O2 hay người dùng cấp Tenant của T1
```

## IAM-FR-018 — Xem chi tiết người dùng

### IAM-AC-054 — Xem chi tiết người dùng có nhiều vai trò `[REVIEW]`

- FR: `IAM-FR-018` · BR: `IAM-BR-025`

```gherkin
Given người dùng "user01" được gán hai vai trò: "SalesMgr" và "ProjectMgr"
When quản trị viên xem chi tiết "user01"
Then thấy đầy đủ cả hai vai trò "SalesMgr" và "ProjectMgr"
And thấy phạm vi (Tenant / Org + tên tổ chức) và đơn vị tổ chức (nếu có) của người dùng
```

## IAM-FR-020 — Cập nhật vai trò của người dùng

### IAM-AC-055 — Gán thêm vai trò thứ hai — quyền hợp nhất `[REVIEW]`

- FR: `IAM-FR-020` · BR: `IAM-BR-025`, `IAM-BR-028`

```gherkin
Given người dùng "user01" đang có vai trò "SalesMgr" (permission A, B)
When quản trị viên gán thêm vai trò "ProjectMgr" (permission B, C)
Then người dùng "user01" giữ cả hai vai trò
And quyền thực tế của "user01" là hợp nhất A, B, C
```

## IAM-FR-021 — Vô hiệu hoá (xoá mềm) người dùng

### IAM-AC-056 — Vô hiệu hoá thành công, không xoá cứng `[REVIEW]`

- FR: `IAM-FR-021` · BR: `IAM-BR-027`, `IAM-BR-028`

```gherkin
Given quản trị viên có cấp vai trò 800, người dùng đích có cấp cao nhất 100
When vô hiệu hoá người dùng đích
Then tài khoản chuyển trạng thái vô hiệu hoá, không đăng nhập được nữa
And dữ liệu và lịch sử thao tác của người dùng vẫn còn trong hệ thống (không xoá cứng)
```

## IAM-FR-022, IAM-FR-023 — Provisioning khi tạo khách thuê / tổ chức

### IAM-AC-057 — Provisioning TenantAdmin và OrgAdmin `[REVIEW]`

- FR: `IAM-FR-022`, `IAM-FR-023` · BR: `IAM-BR-020`, `IAM-BR-021`

```gherkin
Given người vận hành tạo khách thuê "Công ty A" kèm thông tin quản trị (tên, email, mật khẩu)
When khách thuê được tạo
Then tài khoản quản trị được tạo ở cấp Tenant, gán vai trò TenantAdmin, có quyền vào site App

Given người vận hành tiếp tục tạo tổ chức "Chi nhánh Hà Nội" trong khách thuê "Công ty A" kèm thông tin quản trị
When tổ chức được tạo
Then tài khoản quản trị được tạo ở cấp Org, gắn đúng tổ chức "Chi nhánh Hà Nội" vừa tạo
And tài khoản có vai trò OrgAdmin
```

## IAM-FR-019 — Cập nhật thông tin người dùng

### IAM-AC-092 — Sửa email thành công — actor có cấp cao hơn target `[REVIEW]`

- FR: `IAM-FR-019` · BR: `IAM-BR-028`

```gherkin
Given quản trị viên có cấp vai trò cao nhất 800, người dùng đích có cấp cao nhất 100
When quản trị viên sửa email của người dùng đích
Then email được cập nhật thành công
```

### IAM-AC-093 — Governance chặn — sửa người dùng có cấp ngang hoặc cao hơn mình → từ chối `[REVIEW]`

- FR: `IAM-FR-019` · BR: `IAM-BR-028`

```gherkin
Given quản trị viên có cấp vai trò cao nhất 800, người dùng đích có cấp cao nhất 800 (ngang) hoặc cao hơn
When quản trị viên sửa thông tin người dùng đích
Then hệ thống từ chối
And thông báo không đủ quyền — chỉ sửa được người dùng có cấp thấp hơn mình
```

### IAM-AC-094 — OrgAdmin sửa người dùng ngoài tổ chức mình → từ chối `[REVIEW]`

- FR: `IAM-FR-019` · BR: `IAM-BR-024`

```gherkin
Given OrgAdmin thuộc tổ chức O1, người dùng đích thuộc tổ chức O2 (khác O1)
When OrgAdmin sửa thông tin người dùng đích
Then hệ thống từ chối — OrgAdmin chỉ sửa người dùng trong tổ chức mình
```

### IAM-AC-095 — Gán vai trò cấp cao hơn mình khi sửa → từ chối `[REVIEW]`

- FR: `IAM-FR-019` · BR: `IAM-BR-028`

```gherkin
Given quản trị viên có cấp vai trò cao nhất là 800
When sửa thông tin người dùng đích và gán thêm vai trò cấp 900
Then hệ thống từ chối
And thông báo không đủ quyền — vai trò gán phải có cấp thấp hơn cấp người thao tác
```
