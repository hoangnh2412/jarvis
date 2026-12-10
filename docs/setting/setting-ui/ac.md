---
kind: AC
module: SET
feature: setting-ui
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-001 — Xem danh sách nhóm cài đặt

### SET-AC-001 — Danh sách nhóm đúng thứ tự `[OK]`

- FR: `SET-FR-001` · BR: `SET-BR-002`

```gherkin
Given danh mục có nhóm "Email" (thứ tự 1) và "Múi giờ" (thứ tự 2)
When xem danh sách nhóm cài đặt
Then "Email" hiện trước "Múi giờ"
And mỗi nhóm hiển thị tên và mô tả
```

## SET-FR-002 — Xem form cài đặt theo nhóm

### SET-AC-002 — Form hiển thị tất cả mục trong nhóm `[OK]`

- FR: `SET-FR-002` · BR: `SET-BR-002`, `SET-BR-004`

```gherkin
Given nhóm "Email" có 5 mục đã khai báo (địa chỉ gửi, tên hiển thị, máy chủ, cổng, mật khẩu)
When xem form nhóm "Email"
Then form hiển thị đủ 5 mục, mỗi mục có nhãn và mô tả
```

### SET-AC-003 — Mục đã lưu → giá trị hiện tại `[OK]`

- FR: `SET-FR-002` · BR: `SET-BR-004`

```gherkin
Given admin tenant A đã lưu "Email.Host" = "smtp.example.com"
When xem form nhóm "Email" của tenant A
Then mục "Email.Host" hiển thị giá trị "smtp.example.com"
```

### SET-AC-004 — Mục chưa lưu → kế thừa hoặc giá trị mặc định `[OK]`

- FR: `SET-FR-002` · BR: `SET-BR-006`, `SET-BR-015`

```gherkin
Given đội vận hành đặt "Timezone.Default" = "Asia/Ho_Chi_Minh" ở phạm vi Platform
  And tenant A chưa lưu giá trị riêng cho mục này
When xem form nhóm "Múi giờ" của tenant A
Then mục "Timezone.Default" hiển thị "Asia/Ho_Chi_Minh" (kế thừa từ Platform)
```

### SET-AC-005 — Ô nhập đúng kiểu `[OK]`

- FR: `SET-FR-002` · BR: `SET-BR-005`, `SET-BR-013`

```gherkin
Given nhóm "Email" có mục kiểu email, kiểu số, kiểu mật khẩu
When xem form nhóm "Email"
Then ô nhập email hiển thị dạng email
And ô nhập số hiển thị dạng số
And ô nhập mật khẩu ẩn ký tự
```
