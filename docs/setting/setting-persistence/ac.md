---
kind: AC
module: SET
feature: setting-persistence
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-003 — Lưu cài đặt theo nhóm

### SET-AC-006 — Lưu form nhóm thành công `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-010`

```gherkin
Given admin tenant A đăng nhập, nhóm "Email" có 3 mục đã khai báo
When nhập giá trị cho cả 3 mục và nhấn Lưu
Then hệ thống lưu thành công cả 3 mục trong nhóm "Email" của tenant A
```

### SET-AC-007 — Mục chưa có → tạo mới khi lưu form `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-010`

```gherkin
Given tenant A chưa lưu giá trị cho mục "Email.Host"
When lưu form nhóm "Email" với "Email.Host" = "smtp.example.com"
Then hệ thống tạo bản ghi mới cho "Email.Host" của tenant A
```

### SET-AC-008 — Mục đã có → cập nhật khi lưu form `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-010`

```gherkin
Given tenant A đã lưu "Email.Host" = "smtp.old.com"
When lưu form nhóm "Email" với "Email.Host" = "smtp.new.com"
Then giá trị "Email.Host" của tenant A được cập nhật thành "smtp.new.com"
```

### SET-AC-009 — Lưu mục chỉ đọc (người dùng thường) → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-007`

```gherkin
Given mục "System.Version" đánh dấu chỉ đọc, đã có giá trị "1.0"
  And người dùng không phải quản trị viên (Admin / TenantAdmin / OrgAdmin)
When lưu form với "System.Version" = "2.0"
Then hệ thống từ chối — mục chỉ đọc, người dùng thường không sửa được
```

### SET-AC-026 — Lưu mục chỉ đọc (quản trị viên) → thành công `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-007`

```gherkin
Given mục "System.Version" đánh dấu chỉ đọc, đã có giá trị "1.0"
  And người dùng là quản trị viên (Admin / TenantAdmin / OrgAdmin)
When lưu form với "System.Version" = "2.0"
Then hệ thống cập nhật "System.Version" thành "2.0"
```

### SET-AC-010 — Giá trị không hợp lệ → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-012`

```gherkin
Given mục "Email.FromAddress" kiểu email
When lưu form với "Email.FromAddress" = "không-phải-email"
Then hệ thống từ chối — giá trị không đúng định dạng email
```

### SET-AC-011 — Mật khẩu rỗng → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-009`

```gherkin
Given nhóm "Email" có mục "Email.Password" kiểu mật khẩu
When lưu form với "Email.Password" để trống
Then hệ thống từ chối — mục nhạy cảm không được rỗng
```

### SET-AC-012 — Mật khẩu → mã hoá khi lưu, giải mã khi đọc `[OK]`

- FR: `SET-FR-003`, `SET-FR-004` · BR: `SET-BR-008`

```gherkin
Given mục "Email.Password" kiểu mật khẩu
When lưu form với "Email.Password" = "s3cret"
Then giá trị được mã hoá trước khi lưu (không lưu "s3cret" dạng rõ)
And khi đọc lại, hệ thống trả về "s3cret" (đã giải mã)
```

### SET-AC-013 — Mục không thuộc nhóm → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-004`, `SET-BR-010`

```gherkin
Given mục "Sms.Provider" thuộc nhóm "SMS"
When lưu form nhóm "Email" kèm mục "Sms.Provider"
Then hệ thống từ chối — mục không thuộc nhóm đang lưu
```

### SET-AC-014 — Mục chưa khai báo → từ chối `[OK]`

- FR: `SET-FR-003`, `SET-FR-005` · BR: `SET-BR-004`

```gherkin
Given mã "Custom.Unknown" chưa có trong danh mục
When lưu form với mã "Custom.Unknown"
Then hệ thống từ chối — mục chưa khai báo
```

## SET-FR-005 — Cập nhật một mục cài đặt

### SET-AC-019 — Cập nhật một mục thành công `[OK]`

- FR: `SET-FR-005` · BR: `SET-BR-004`

```gherkin
Given tenant A đã lưu "Email.Host" = "smtp.old.com"
When cập nhật "Email.Host" = "smtp.new.com"
Then giá trị được cập nhật thành "smtp.new.com"
```

### SET-AC-020 — Cập nhật mục chỉ đọc (người dùng thường) → từ chối `[OK]`

- FR: `SET-FR-005` · BR: `SET-BR-007`

```gherkin
Given mục "System.Version" đánh dấu chỉ đọc
  And người dùng không phải quản trị viên
When cập nhật "System.Version" = "2.0"
Then hệ thống từ chối — mục chỉ đọc, người dùng thường không sửa được
```

## SET-FR-006 — Xoá giá trị một mục cài đặt

### SET-AC-021 — Xoá giá trị thành công `[OK]`

- FR: `SET-FR-006` · BR: `SET-BR-004`

```gherkin
Given tenant A đã lưu giá trị cho "Email.Host"
When xoá giá trị "Email.Host"
Then bản ghi bị xoá
And form hiển thị lại giá trị mặc định (nếu có) cho mục này
```

### SET-AC-022 — Xoá mục chỉ đọc (người dùng thường) → từ chối `[OK]`

- FR: `SET-FR-006` · BR: `SET-BR-007`

```gherkin
Given mục "System.Version" đánh dấu chỉ đọc, đã có giá trị
  And người dùng không phải quản trị viên
When xoá giá trị "System.Version"
Then hệ thống từ chối — mục chỉ đọc, người dùng thường không xoá được
```

## Quyền theo phạm vi (SET-BR-016)

### SET-AC-028 — Admin tenant xem cài đặt Org → được phép `[OK]`

- FR: `SET-FR-002` · BR: `SET-BR-016`

```gherkin
Given admin tenant A có quyền "Quản lý cài đặt tenant"
  And Org B thuộc tenant A
  And admin tenant A không có quyền riêng "Xem cài đặt Org" ở Org B
When admin tenant A xem form cài đặt của Org B
Then hệ thống cho phép — quyền tenant bao trùm xuống Org
```

### SET-AC-029 — Admin tenant sửa cài đặt Org → được phép `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-016`

```gherkin
Given admin tenant A có quyền "Quản lý cài đặt tenant"
  And Org B thuộc tenant A
When admin tenant A lưu cài đặt của Org B
Then hệ thống lưu thành công — quyền tenant bao trùm cho phép sửa Org
```

### SET-AC-030 — Người dùng Org không có quyền → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-016`

```gherkin
Given người dùng thuộc Org B
  And không có quyền "Quản lý cài đặt Org" lẫn "Quản lý cài đặt tenant"
When sửa cài đặt của Org B
Then hệ thống từ chối — thiếu quyền
```

### SET-AC-031 — Quyền Org không sửa được phạm vi Tenant → từ chối `[OK]`

- FR: `SET-FR-003` · BR: `SET-BR-016`

```gherkin
Given người dùng Org B có quyền "Quản lý cài đặt Org"
  And không có quyền "Quản lý cài đặt tenant"
When sửa cài đặt ở phạm vi tenant (không phải Org)
Then hệ thống từ chối — quyền Org không cho sửa phạm vi trên
```
