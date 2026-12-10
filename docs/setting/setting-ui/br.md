---
kind: BR
module: SET
feature: setting-ui
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `SET-BR-001` | Cấu hình chia thành **ba phạm vi**: **(1)** chung cho nền tảng (Platform) — áp toàn bộ hệ thống; **(2)** riêng từng tenant — áp cho tenant đó và mọi tổ chức bên trong; **(3)** riêng từng tổ chức (Org) — chỉ áp cho tổ chức đó. Giá trị mỗi phạm vi tách biệt. | `[OK]` |
| `SET-BR-002` | Mỗi mục cấu hình thuộc đúng **một nhóm**. Nhóm có tên, mô tả và thứ tự hiển thị. | `[OK]` |
| `SET-BR-004` | Danh mục cấu hình (nhóm + mã + kiểu + giá trị mặc định) được **khai báo trước** trong mã nguồn sản phẩm. Mục chưa khai báo thì không tạo, không sửa, không xoá được. | `[OK]` |
| `SET-BR-005` | Mỗi mục có **kiểu giá trị**: văn bản, văn bản dài, số, email, mật khẩu, chọn một (combobox / radio), chọn nhiều, bật/tắt, ngày, ngày giờ, ảnh. Kiểu quyết định cách nhập và cách kiểm tra giá trị. | `[OK]` |
| `SET-BR-006` | Mỗi mục có thể có **giá trị mặc định**. Khi phạm vi đang xem chưa đặt giá trị, form hiển thị giá trị kế thừa từ phạm vi trên hoặc giá trị mặc định (xem `SET-BR-015`). | `[OK]` |
| `SET-BR-007` | Mục đánh dấu **chỉ đọc** thì người dùng thường không sửa được. Chỉ quản trị viên nền tảng (Admin), quản trị viên tenant (TenantAdmin) hoặc quản trị viên tổ chức (OrgAdmin) mới được phép sửa. | `[OK]` |
| `SET-BR-011` | Mỗi tenant có **bộ giá trị riêng**, tách biệt với tenant khác. Tenant này không thấy và không sửa được giá trị của tenant kia. | `[OK]` |
| `SET-BR-013` | Mục cấu hình kiểu lựa chọn (combobox, radio, chọn nhiều) kèm **danh sách giá trị cho phép**; mục kiểu khác có thể kèm ràng buộc (độ dài tối đa, số chữ số thập phân, regex…). | `[OK]` |
| `SET-BR-014` | Mỗi tổ chức (Org) trong cùng tenant có **bộ giá trị riêng**, tách biệt với Org khác. Org này không thấy và không sửa được giá trị của Org kia. | `[OK]` |
| `SET-BR-015` | **Kế thừa phạm vi.** Khi đọc giá trị, hệ thống tìm theo thứ tự: giá trị riêng Org → giá trị riêng tenant → giá trị chung Platform → giá trị mặc định từ danh mục. Trả về giá trị đầu tiên tìm thấy. | `[OK]` |
| `SET-BR-016` | Sửa cài đặt ở mỗi phạm vi cần **quyền**, không cho sửa phạm vi trên: quyền Org không sửa được giá trị Tenant hay Platform; quyền Tenant không sửa được giá trị Platform. **Chiều ngược lại**, admin tenant có quyền quản lý cài đặt tenant thì cũng được sửa cài đặt riêng của các Org trong tenant đó và Org trong tenant con — không cần phân quyền riêng tại từng Org. | `[OK]` |
