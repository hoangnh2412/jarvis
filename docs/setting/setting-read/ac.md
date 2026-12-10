---
kind: AC
module: SET
feature: setting-read
---

**Tag đọc lại:** `[OK]` = đã confirm · `[OK]` = chưa confirm / vừa đổi.

## SET-FR-004 — Đọc giá trị cài đặt

### SET-AC-015 — Đọc giá trị — trả plaintext `[OK]`

- FR: `SET-FR-004` · BR: `SET-BR-008`

```gherkin
Given tenant A đã lưu "Email.Host" = "smtp.example.com"
When module nghiệp vụ đọc giá trị "Email.Host" trong phạm vi tenant A
Then nhận được "smtp.example.com"
```

### SET-AC-016 — Chưa có bản ghi ở phạm vi hiện tại → kế thừa phạm vi trên `[OK]`

- FR: `SET-FR-004` · BR: `SET-BR-015`

```gherkin
Given đội vận hành đặt "Email.Host" = "smtp.platform.com" ở phạm vi Platform
  And tenant A chưa lưu giá trị riêng cho "Email.Host"
When module đọc "Email.Host" trong phạm vi tenant A
Then nhận được "smtp.platform.com" (kế thừa từ Platform)
```

### SET-AC-027 — Không có giá trị ở mọi phạm vi → trả rỗng `[OK]`

- FR: `SET-FR-004` · BR: `SET-BR-015`

```gherkin
Given chưa có giá trị cho "Custom.Key" ở Org, tenant và Platform
  And mục "Custom.Key" không có giá trị mặc định
When module đọc "Custom.Key"
Then nhận được rỗng (không lỗi)
```

### SET-AC-017 — Phạm vi Platform — giá trị tách biệt với tenant `[OK]`

- FR: `SET-FR-004` · BR: `SET-BR-001`, `SET-BR-011`

```gherkin
Given đội vận hành đặt "Timezone.Default" = "Asia/Ho_Chi_Minh" ở phạm vi Platform
  And admin tenant A đặt "Timezone.Default" = "Asia/Tokyo" ở phạm vi tenant A
When đọc "Timezone.Default" ở phạm vi Platform
Then giá trị là "Asia/Ho_Chi_Minh" — không bị ảnh hưởng bởi tenant A
```

### SET-AC-018 — Phạm vi tenant — giá trị tách biệt giữa các tenant `[OK]`

- FR: `SET-FR-004` · BR: `SET-BR-001`, `SET-BR-011`

```gherkin
Given admin tenant A đặt "Email.Host" = "smtp.a.com"
  And admin tenant B đặt "Email.Host" = "smtp.b.com"
When đọc "Email.Host" trong phạm vi tenant A
Then giá trị là "smtp.a.com"
And đọc trong phạm vi tenant B → "smtp.b.com"
```
