---
kind: AC
module: IAM
feature: iam-data-scope
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

## IAM-FR-035 — Xem danh sách chính sách phạm vi chuẩn

### IAM-AC-079 — Liệt kê 7 chính sách chuẩn `[REVIEW]`

- FR: `IAM-FR-035` · BR: `IAM-BR-044`, `IAM-BR-045`

```gherkin
Given hệ thống có sẵn 7 chính sách chuẩn: SameTenant, SameOrg, SameOrganizationalUnit, SameLegalEntity, WithinOuSubtree, OwnerOnly, ApproveLimit
When mở danh sách chính sách phạm vi
Then thấy đủ 7 chính sách: mã, tên, mô tả, số quy tắc, vai trò đang dùng
And không có mục nào để "tạo chính sách mới"
```

## IAM-FR-036 — Xem chi tiết điều kiện một chính sách

### IAM-AC-080 — Xem chi tiết chính sách ApproveLimit `[REVIEW]`

- FR: `IAM-FR-036` · BR: `IAM-BR-041`, `IAM-BR-042`, `IAM-BR-043`

```gherkin
Given chính sách "ApproveLimit" có quy tắc: Resource.Amount <= User.ApproveLimit
When quản trị viên xem chi tiết chính sách "ApproveLimit"
Then thấy quy tắc với vế trái "Resource.Amount", phép so sánh "<=", vế phải "User.ApproveLimit"
```

## IAM-FR-037 — Tự động gắn phạm vi khi tạo bản ghi mới

### IAM-AC-081 — Tạo bản ghi mới — hệ thống tự gắn khách thuê/tổ chức/người tạo `[REVIEW]`

- FR: `IAM-FR-037` · BR: `IAM-BR-046`

```gherkin
Given người dùng "user01" thuộc khách thuê T1, tổ chức O1
When "user01" tạo một bản ghi dữ liệu mới (ví dụ: đơn hàng)
Then bản ghi được gắn khách thuê T1, tổ chức O1, người tạo "user01"
And người dùng không tự nhập các thông tin phạm vi này
```

## IAM-FR-038 — Chặn đổi phạm vi dữ liệu sang khách thuê/tổ chức khác

### IAM-AC-082 — Sửa bản ghi — chặn đổi sang tổ chức khác `[REVIEW]`

- FR: `IAM-FR-038` · BR: `IAM-BR-046`

```gherkin
Given bản ghi thuộc tổ chức O1
When người dùng gửi yêu cầu sửa, đổi tổ chức của bản ghi sang O2
Then hệ thống từ chối
And bản ghi vẫn thuộc tổ chức O1
```

### IAM-AC-083 — Sửa bản ghi — chặn đổi sang khách thuê khác `[REVIEW]`

- FR: `IAM-FR-038` · BR: `IAM-BR-046`

```gherkin
Given bản ghi thuộc khách thuê T1
When người dùng gửi yêu cầu sửa, đổi khách thuê của bản ghi sang T2
Then hệ thống từ chối
And bản ghi vẫn thuộc khách thuê T1
```

### IAM-AC-084 — Sửa bản ghi — các trường khác vẫn sửa được bình thường `[REVIEW]`

- FR: `IAM-FR-038`

```gherkin
Given bản ghi thuộc tổ chức O1, có trường "Ghi chú" đang trống
When người dùng sửa trường "Ghi chú" (không đụng tổ chức/khách thuê)
Then bản ghi được cập nhật thành công
```

## IAM-FR-039 — Kiểm tra quyền truy cập theo công thức RBAC AND ABAC

### IAM-AC-085 — RBAC từ chối → dừng ngay, không kiểm ABAC `[REVIEW]`

- FR: `IAM-FR-039` · BR: `IAM-BR-040`

```gherkin
Given người dùng không có permission cho hành động "Invoice.Approve"
When gọi chức năng duyệt hoá đơn
Then hệ thống từ chối ngay vì không đạt RBAC
And không kiểm chính sách phạm vi (ABAC)
```

### IAM-AC-086 — RBAC đạt, ABAC đúng → cho phép `[REVIEW]`

- FR: `IAM-FR-039` · BR: `IAM-BR-040`, `IAM-BR-041`

```gherkin
Given người dùng có permission "Invoice.Approve" và vai trò gán policy "SameOrg"
And hoá đơn cần duyệt thuộc cùng tổ chức với người dùng
When gọi chức năng duyệt hoá đơn
Then hệ thống cho phép
```

### IAM-AC-087 — RBAC đạt, ABAC sai → từ chối `[REVIEW]`

- FR: `IAM-FR-039` · BR: `IAM-BR-040`, `IAM-BR-041`

```gherkin
Given người dùng có permission "Invoice.Approve" và vai trò gán policy "SameOrg"
And hoá đơn cần duyệt thuộc tổ chức khác với người dùng
When gọi chức năng duyệt hoá đơn
Then hệ thống từ chối vì không đạt điều kiện phạm vi
```

### IAM-AC-088 — Vai trò có nhiều policy (AND) — phải thoả tất cả `[REVIEW]`

- FR: `IAM-FR-039` · BR: `IAM-BR-041`

```gherkin
Given vai trò của người dùng gán hai policy: "SameOrg" và "ApproveLimit"
And bản ghi cùng tổ chức nhưng vượt hạn mức phê duyệt của người dùng
When gọi chức năng duyệt
Then hệ thống từ chối vì chưa thoả policy "ApproveLimit" (dù đã thoả "SameOrg")
```

### IAM-AC-089 — Một policy có nhiều quy tắc (OR) — thoả một quy tắc là đủ `[REVIEW]`

- FR: `IAM-FR-039` · BR: `IAM-BR-041`

```gherkin
Given policy "OwnerOnly" có hai quy tắc: Resource.CreatedBy == User.Id, hoặc Resource.AssignedTo == User.Id
And bản ghi không do người dùng tạo nhưng được giao (AssignedTo) cho người dùng
When gọi chức năng xem bản ghi
Then hệ thống cho phép vì đã thoả quy tắc thứ hai
```

## IAM-FR-040 — Áp dụng phạm vi theo cây cơ cấu tổ chức

### IAM-AC-090 — Scope theo cây OU — trưởng phòng cha duyệt được hồ sơ phòng con `[REVIEW]`

- FR: `IAM-FR-040` · BR: `IAM-BR-045`

```gherkin
Given vai trò "Trưởng phòng" gán policy "WithinOuSubtree"
And người dùng phụ trách đơn vị "Phòng Kinh doanh" (có đơn vị con "Phòng Kinh doanh Miền Bắc")
When người dùng duyệt hồ sơ thuộc đơn vị con "Phòng Kinh doanh Miền Bắc"
Then hệ thống cho phép
```

## IAM-FR-041 — Ghi nhận yêu cầu chính sách phạm vi mới

### IAM-AC-091 — Gửi yêu cầu chính sách phạm vi mới khi 7 chuẩn chưa đủ `[REVIEW]`

- FR: `IAM-FR-041` · BR: `IAM-BR-044`

```gherkin
Given quản trị viên cần một điều kiện phạm vi không có trong 7 chính sách chuẩn
When tìm chức năng "tạo chính sách mới" trên giao diện quản trị
Then không có chức năng tự tạo chính sách qua giao diện
And quản trị viên gửi yêu cầu bổ sung chính sách tới đội phát triển
```
