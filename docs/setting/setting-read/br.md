---
kind: BR
module: SET
feature: setting-read
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `SET-BR-001` | Cấu hình chia thành **ba phạm vi**: **(1)** chung cho nền tảng (Platform) — áp toàn bộ hệ thống; **(2)** riêng từng tenant — áp cho tenant đó và mọi tổ chức bên trong; **(3)** riêng từng tổ chức (Org) — chỉ áp cho tổ chức đó. Giá trị mỗi phạm vi tách biệt. | `[OK]` |
| `SET-BR-004` | Danh mục cấu hình (nhóm + mã + kiểu + giá trị mặc định) được **khai báo trước** trong mã nguồn sản phẩm. Mục chưa khai báo thì không tạo, không sửa, không xoá được. | `[OK]` |
| `SET-BR-008` | Mục nhạy cảm (mật khẩu, khoá bí mật) được **mã hoá khi lưu**. Người dùng đọc lại vẫn thấy giá trị gốc; giá trị mã hoá không lộ ra ngoài. | `[OK]` |
| `SET-BR-011` | Mỗi tenant có **bộ giá trị riêng**, tách biệt với tenant khác. Tenant này không thấy và không sửa được giá trị của tenant kia. | `[OK]` |
| `SET-BR-014` | Mỗi tổ chức (Org) trong cùng tenant có **bộ giá trị riêng**, tách biệt với Org khác. Org này không thấy và không sửa được giá trị của Org kia. | `[OK]` |
| `SET-BR-015` | **Kế thừa phạm vi.** Khi đọc giá trị, hệ thống tìm theo thứ tự: giá trị riêng Org → giá trị riêng tenant → giá trị chung Platform → giá trị mặc định từ danh mục. Trả về giá trị đầu tiên tìm thấy. | `[OK]` |
