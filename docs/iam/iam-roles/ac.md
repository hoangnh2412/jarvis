---
kind: AC
module: IAM
feature: iam-roles
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-024 — Tạo vai trò nghiệp vụ

### IAM-AC-058 — OrgAdmin tạo vai trò thành công, gắn vào đúng tổ chức `[REVIEW]`

- FR: `IAM-FR-024` · BR: `IAM-BR-032`, `IAM-BR-033`, `IAM-BR-039`

```gherkin
Given OrgAdmin của tổ chức O1 có cấp vai trò 800
When tạo vai trò "Sales Manager" với cấp 500
Then vai trò được tạo thành công, gắn vào tổ chức O1
And vai trò không phải System Role
```

### IAM-AC-059 — TenantAdmin tạo vai trò thành công, gắn vào đúng khách thuê `[REVIEW]`

- FR: `IAM-FR-024` · BR: `IAM-BR-032`, `IAM-BR-033`, `IAM-BR-039`

```gherkin
Given TenantAdmin của khách thuê T1 có cấp vai trò 900
When tạo vai trò "Director" với cấp 700
Then vai trò được tạo thành công, gắn vào khách thuê T1
And vai trò không phải System Role
```

### IAM-AC-060 — Tạo vai trò cấp cao hơn hoặc ngang mình → từ chối `[REVIEW]`

- FR: `IAM-FR-024` · BR: `IAM-BR-033`

```gherkin
Given quản trị viên có cấp vai trò 800
When tạo vai trò với cấp 800 hoặc cao hơn
Then hệ thống từ chối (strictly lower)
And thông báo cấp vai trò phải thấp hơn cấp người thao tác
```

### IAM-AC-061 — Tạo vai trò từ bộ mẫu gợi ý `[REVIEW]`

- FR: `IAM-FR-024` · BR: `IAM-BR-037`

```gherkin
Given quản trị viên chọn tạo vai trò mới và chọn mẫu "Kế toán"
When xác nhận tạo
Then vai trò mới được tạo với tên, permission, policy điền sẵn theo mẫu "Kế toán"
And quản trị viên vẫn chỉnh sửa được permission/policy sau khi tạo
```

## IAM-FR-025 — Xem danh sách vai trò

### IAM-AC-062 — OrgAdmin thấy vai trò hệ thống và vai trò nghiệp vụ trong tổ chức mình `[REVIEW]`

- FR: `IAM-FR-025` · BR: `IAM-BR-030`, `IAM-BR-032`

```gherkin
Given OrgAdmin thuộc tổ chức O1, khách thuê T1 còn có tổ chức O2 với vai trò nghiệp vụ riêng
When mở danh sách vai trò
Then danh sách chứa 3 vai trò hệ thống (Admin, TenantAdmin, OrgAdmin) và vai trò nghiệp vụ trong O1
And không chứa vai trò nghiệp vụ của tổ chức O2 hay vai trò nghiệp vụ cấp Tenant
```

## IAM-FR-027 — Cập nhật vai trò nghiệp vụ

### IAM-AC-063 — Cập nhật tên hiển thị thành công `[REVIEW]`

- FR: `IAM-FR-027` · BR: `IAM-BR-033`

```gherkin
Given quản trị viên có cấp 800, vai trò "SalesMgr" có cấp 500
When đổi tên hiển thị thành "Sales Manager"
Then tên hiển thị được cập nhật
```

### IAM-AC-064 — Cập nhật vai trò hệ thống → từ chối `[REVIEW]`

- FR: `IAM-FR-027` · BR: `IAM-BR-031`

```gherkin
Given vai trò "TenantAdmin" là System Role
When cập nhật tên hiển thị
Then hệ thống từ chối
```

## IAM-FR-028 — Xoá vai trò nghiệp vụ

### IAM-AC-065 — Xoá vai trò thành công `[REVIEW]`

- FR: `IAM-FR-028` · BR: `IAM-BR-033`

```gherkin
Given quản trị viên có cấp 800, vai trò "Intern" có cấp 50
When xoá vai trò "Intern"
Then vai trò bị loại khỏi danh sách
```

### IAM-AC-066 — Xoá vai trò hệ thống → từ chối `[REVIEW]`

- FR: `IAM-FR-028` · BR: `IAM-BR-031`

```gherkin
Given vai trò "OrgAdmin" là System Role
When xoá vai trò "OrgAdmin"
Then hệ thống từ chối
```

## IAM-FR-029 — Gán permission cho vai trò

### IAM-AC-067 — Gán permission thành công `[REVIEW]`

- FR: `IAM-FR-029` · BR: `IAM-BR-034`, `IAM-BR-038`

```gherkin
Given quản trị viên có permission "Expense.Approve"
And vai trò "CFO" có cấp thấp hơn mình, không phải System Role
When gán permission "Expense.Approve" cho vai trò "CFO"
Then permission được gán thành công
```

### IAM-AC-068 — Gán permission mà mình không có → từ chối `[REVIEW]`

- FR: `IAM-FR-029` · BR: `IAM-BR-038`

```gherkin
Given quản trị viên không có permission "Accounting.Edit"
When gán permission "Accounting.Edit" cho vai trò
Then hệ thống từ chối
And thông báo không thể cấp quyền mình không có
```

### IAM-AC-069 — Gán permission không có trong catalog → từ chối `[REVIEW]`

- FR: `IAM-FR-029` · BR: `IAM-BR-035`

```gherkin
Given permission "NonExistent.Action" không có trong danh mục
When gán permission đó cho vai trò
Then hệ thống từ chối
```

### IAM-AC-070 — Gán permission cho vai trò hệ thống → từ chối `[REVIEW]`

- FR: `IAM-FR-029` · BR: `IAM-BR-031`

```gherkin
Given vai trò "Admin" là System Role
When gán thêm permission
Then hệ thống từ chối
```

## IAM-FR-030 — Bỏ permission khỏi vai trò

### IAM-AC-071 — Bỏ permission thành công `[REVIEW]`

- FR: `IAM-FR-030`

```gherkin
Given vai trò "CFO" đang có permission "Expense.Approve", không phải System Role
When bỏ permission "Expense.Approve" khỏi vai trò
Then permission được bỏ thành công
```

## IAM-FR-031 — Đặt toàn bộ permission cho vai trò

### IAM-AC-072 — Đặt lại toàn bộ permission `[REVIEW]`

- FR: `IAM-FR-031` · BR: `IAM-BR-033`, `IAM-BR-038`

```gherkin
Given vai trò "SalesMgr" đang có permission A, B
When đặt toàn bộ permission thành B, C
Then vai trò có permission B, C
And permission A bị bỏ
```

## IAM-FR-032 — Gán / bỏ policy cho vai trò

### IAM-AC-073 — Gán policy cho vai trò thành công `[REVIEW]`

- FR: `IAM-FR-032` · BR: `IAM-BR-036`

```gherkin
Given vai trò "CFO" không phải System Role
When gán policy "SameOrg" cho vai trò
Then policy được gán thành công
And chi tiết vai trò hiển thị policy "SameOrg"
```

### IAM-AC-074 — Bỏ policy khiến vai trò vượt phạm vi người thao tác → từ chối `[REVIEW]`

- FR: `IAM-FR-032` · BR: `IAM-BR-038`

```gherkin
Given người thao tác chỉ có phạm vi "SameOrg" (giới hạn trong tổ chức của mình)
And vai trò "RegionalSales" đang có policy "SameOrg"
When người thao tác bỏ policy "SameOrg" khỏi vai trò "RegionalSales"
Then hệ thống từ chối
And thông báo việc bỏ sẽ khiến vai trò nhìn thấy dữ liệu ngoài phạm vi của người thao tác
```

### IAM-AC-075 — Bỏ policy không nới rộng phạm vi → cho phép `[REVIEW]`

- FR: `IAM-FR-032` · BR: `IAM-BR-038`

```gherkin
Given vai trò "RegionalSales" đang có hai policy: "SameOrg" và "ApproveLimit"
And người thao tác có cả hai phạm vi "SameOrg" và "ApproveLimit"
When người thao tác bỏ policy "ApproveLimit", vẫn giữ lại "SameOrg"
Then hệ thống cho phép
And vai trò vẫn bị giới hạn bởi policy "SameOrg" còn lại — không vượt phạm vi người thao tác
```

### IAM-AC-076 — Gán policy cho vai trò hệ thống → từ chối `[REVIEW]`

- FR: `IAM-FR-032` · BR: `IAM-BR-031`

```gherkin
Given vai trò "TenantAdmin" là System Role
When gán thêm policy
Then hệ thống từ chối
```

## IAM-FR-033 — Xem danh mục quyền

### IAM-AC-077 — Xem catalog quyền — phân biệt site Platform và site App `[REVIEW]`

- FR: `IAM-FR-033` · BR: `IAM-BR-035`

```gherkin
Given quản trị viên đăng nhập site App
When mở danh mục quyền
Then thấy danh sách permission dành cho site App, phân nhóm theo module
And danh sách không chứa quyền chỉ dành cho site Platform
```

## IAM-FR-034 — Xem quyền của tôi

### IAM-AC-078 — Xem quyền của tôi — nhiều vai trò hợp nhất và Admin toàn quyền `[REVIEW]`

- FR: `IAM-FR-034` · BR: `IAM-BR-025` (iam-users), `IAM-BR-031`

```gherkin
Given người dùng có vai trò "SalesMgr" (permission A, B) và "ProjectMgr" (permission B, C)
When gọi xem quyền của tôi
Then nhận danh sách hợp nhất: A, B, C (không trùng)

Given người dùng có vai trò "Admin"
When gọi xem quyền của tôi
Then nhận chỉ báo toàn quyền (full access)
And không có chính sách phạm vi dữ liệu nào áp dụng
```

## IAM-FR-026 — Xem chi tiết vai trò

### IAM-AC-096 — Xem chi tiết vai trò nghiệp vụ — đủ permission và policy đã gán `[REVIEW]`

- FR: `IAM-FR-026` · BR: `IAM-BR-039`

```gherkin
Given vai trò nghiệp vụ "CFO" đã gán permission "Expense.Approve", "Accounting.View" và policy "SameOrg"
When quản trị viên xem chi tiết vai trò "CFO"
Then thấy đầy đủ tên, cấp, loại vai trò (Business Role)
And thấy đầy đủ danh sách permission đã gán: "Expense.Approve", "Accounting.View"
And thấy đầy đủ danh sách policy đã gán: "SameOrg"
```
