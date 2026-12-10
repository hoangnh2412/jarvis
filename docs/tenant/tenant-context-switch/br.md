---
kind: br
module: TEN
feature: tenant-context-switch
status: draft
---

# Luật nghiệp vụ — tenant-context-switch

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `TEN-BR-009` | Đổi **ngữ cảnh làm việc** (tenant đang thao tác, Org đang thao tác) của tài khoản đang đăng nhập — logic đặt ở **module IAM** (không phải Tenant), vì đây là hành vi của phiên đăng nhập, không phải cấu trúc tenant. Cơ chế — hai quyền tách biệt, mỗi quyền là một cổng chung (áp cho mọi tenant con / mọi Org, không cấp riêng từng tenant/Org): **"chuyển tenant"** — không có thì khoá cứng ở tenant trong JWT, không đổi sang tenant con nào được. **"chuyển org"** — không có thì khoá cứng ở **đúng Org trong JWT**, không chọn được Org nào khác, **kể cả Org khác cùng tenant lẫn Org thuộc tenant con**; có quyền này mới được đổi Org, và nếu Org đó thuộc tenant con thì còn phải có thêm quyền "chuyển tenant" để vào đúng tenant con đó trước. Quản trị tenant gốc tự cấp hai quyền này qua gán vai trò. Triển khai: FE dùng quyền để ẩn/hiện ô chọn tenant/Org trên switcher; BE kiểm ở middleware — tenantId hoặc orgId trong request khác JWT thì bắt buộc qua đúng quyền tương ứng trước khi cho đổi. Nội dung đầy đủ viết ở IAM DOC-04 khi tới lượt (doc-debt #8); code chưa kiểm hai quyền này (doc-debt #10). | `[OK]` |

## Việc còn mở

| # | Việc còn thiếu | Luật liên quan | Ghi chú |
|---|-----------------|-----------------|---------|
| 1 | Module IAM chưa có DOC-04 — chưa có chỗ viết nội dung thật của luật đổi ngữ cảnh | `TEN-BR-009` | doc-debt #8 |
| 2 | Code chưa kiểm 2 quyền "chuyển tenant" / "chuyển org" — hiện tự động theo cây, chưa gate theo quyền | `TEN-BR-009` | doc-debt #10 |
