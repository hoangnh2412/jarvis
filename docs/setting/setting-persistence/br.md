---
kind: BR
module: SET
feature: setting-persistence
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `SET-BR-004` | Danh mục cấu hình (nhóm + mã + kiểu + giá trị mặc định) được **khai báo trước** trong mã nguồn sản phẩm. Mục chưa khai báo thì không tạo, không sửa, không xoá được. | `[OK]` |
| `SET-BR-007` | Mục đánh dấu **chỉ đọc** thì người dùng thường không sửa được. Chỉ quản trị viên nền tảng (Admin), quản trị viên tenant (TenantAdmin) hoặc quản trị viên tổ chức (OrgAdmin) mới được phép sửa. | `[OK]` |
| `SET-BR-008` | Mục nhạy cảm (mật khẩu, khoá bí mật) được **mã hoá khi lưu**. Người dùng đọc lại vẫn thấy giá trị gốc; giá trị mã hoá không lộ ra ngoài. | `[OK]` |
| `SET-BR-009` | Không được lưu giá trị **rỗng** cho mục nhạy cảm — hệ thống từ chối và báo lỗi. | `[OK]` |
| `SET-BR-010` | Có thể **lưu nhiều mục cùng nhóm trong một lần** (lưu cả form). Mọi mục gửi lên phải thuộc đúng nhóm và đã khai báo. | `[OK]` |
| `SET-BR-012` | Giá trị được **kiểm tra theo kiểu** trước khi lưu: email đúng định dạng, số trong phạm vi cho phép, lựa chọn nằm trong danh sách, v.v. Giá trị không hợp lệ bị từ chối. | `[OK]` |
| `SET-BR-014` | Mỗi tổ chức (Org) trong cùng tenant có **bộ giá trị riêng**, tách biệt với Org khác. Org này không thấy và không sửa được giá trị của Org kia. | `[OK]` |
| `SET-BR-016` | Sửa cài đặt ở mỗi phạm vi cần **quyền**, không cho sửa phạm vi trên: quyền Org không sửa được giá trị Tenant hay Platform; quyền Tenant không sửa được giá trị Platform. **Chiều ngược lại**, admin tenant có quyền quản lý cài đặt tenant thì cũng được sửa cài đặt riêng của các Org trong tenant đó và Org trong tenant con — không cần phân quyền riêng tại từng Org. | `[OK]` |
