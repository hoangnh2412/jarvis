---
kind: AC
module: SET
feature: setting-catalog
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-007 — Khai báo danh mục cài đặt

### SET-AC-023 — Khai báo nhóm + mục thành công `[OK]`

- FR: `SET-FR-007` · BR: `SET-BR-003`, `SET-BR-004`

```gherkin
Given nhà phát triển khai báo nhóm "Email" và mục "Email.Host" (kiểu văn bản)
When hệ thống khởi động
Then nhóm "Email" và mục "Email.Host" có trong danh mục
And form nhóm "Email" hiển thị mục "Email.Host"
```

### SET-AC-024 — Mã trùng → lỗi khi khởi động `[OK]`

- FR: `SET-FR-007` · BR: `SET-BR-003`

```gherkin
Given hai nơi cùng khai báo mục mã "Email.Host"
When hệ thống khởi động
Then hệ thống báo lỗi mã trùng và không khởi động được
```

### SET-AC-025 — Kiểu mật khẩu tự bật mã hoá `[OK]`

- FR: `SET-FR-007` · BR: `SET-BR-008`

```gherkin
Given nhà phát triển khai báo mục "Email.Password" kiểu mật khẩu, không tự đánh dấu mã hoá
When hệ thống nạp danh mục
Then mục "Email.Password" tự động được đánh dấu mã hoá khi lưu
```
