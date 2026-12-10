---
kind: BR
module: ORG
feature: org-provisioning
---

# Business Rules — org-provisioning

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `ORG-BR-002` | Mỗi Org có **mã duy nhất trong cùng tenant** và một tên hiển thị. Mã không đổi sau khi tạo. | `[REVIEW]` |
| `ORG-BR-003` | Org có **tối đa một Org cha cùng tenant**; không tạo vòng (con không được làm cha của tổ tiên). Org không có cha là Org gốc; có thể có nhiều Org gốc trong một tenant. | `[REVIEW]` |
| `ORG-BR-004` | Tạo Org **luôn kèm tài khoản quản trị đầu tiên** của Org đó, để có người vào dựng tiếp. Thiếu → từ chối tạo. | `[REVIEW]` |
| `ORG-BR-005` | **Không tạo Org dưới tenant đang khoá ghi hoặc khoá hẳn.** Mức khoá thật của tenant (tính cả chuỗi tenant cha) ≥ khoá ghi → từ chối. | `[REVIEW]` |
| `ORG-BR-006` | **Không tạo Org con dưới Org cha đang khoá ghi hoặc khoá hẳn.** Mức khoá thật của Org cha (tính cả chuỗi Org cha + tenant) ≥ khoá ghi → từ chối. | `[REVIEW]` |

## Use case minh hoạ

- Đội vận hành tạo "Chi nhánh Hà Nội" trong tenant Công ty A kèm admin (`ORG-BR-004`). Admin Chi nhánh đăng nhập, cập nhật địa chỉ, ngân hàng vào hồ sơ tổ chức để xuất hoá đơn (`ORG-BR-008`).
- Admin A tạo "Cửa hàng 1" dưới "Chi nhánh Hà Nội" (Org cha-con, `ORG-BR-003`).
- Admin A định tạo Org mới khi tenant A đang khoá ghi → bị từ chối (`ORG-BR-005`).
