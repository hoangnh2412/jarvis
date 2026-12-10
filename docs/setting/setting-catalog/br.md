---
kind: BR
module: SET
feature: setting-catalog
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `SET-BR-003` | Mỗi mục cấu hình có **mã duy nhất** trong toàn danh mục (không phân biệt hoa thường). Mã không đổi sau khi khai báo. | `[OK]` |
| `SET-BR-004` | Danh mục cấu hình (nhóm + mã + kiểu + giá trị mặc định) được **khai báo trước** trong mã nguồn sản phẩm. Mục chưa khai báo thì không tạo, không sửa, không xoá được. | `[OK]` |
| `SET-BR-005` | Mỗi mục có **kiểu giá trị**: văn bản, văn bản dài, số, email, mật khẩu, chọn một (combobox / radio), chọn nhiều, bật/tắt, ngày, ngày giờ, ảnh. Kiểu quyết định cách nhập và cách kiểm tra giá trị. | `[OK]` |
| `SET-BR-008` | Mục nhạy cảm (mật khẩu, khoá bí mật) được **mã hoá khi lưu**. Người dùng đọc lại vẫn thấy giá trị gốc; giá trị mã hoá không lộ ra ngoài. | `[OK]` |
| `SET-BR-013` | Mục cấu hình kiểu lựa chọn (combobox, radio, chọn nhiều) kèm **danh sách giá trị cho phép**; mục kiểu khác có thể kèm ràng buộc (độ dài tối đa, số chữ số thập phân, regex…). | `[OK]` |
