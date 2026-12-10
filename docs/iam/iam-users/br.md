---
kind: BR
module: IAM
feature: iam-users
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `IAM-BR-020` | Người dùng thuộc đúng **một trong hai cấp phạm vi**: **cấp Tenant** (không gắn tổ chức — làm việc trong phạm vi toàn khách thuê, chuyển vào từng tổ chức con khi cần) hoặc **cấp Org** (gắn đúng **một** tổ chức cụ thể trong khách thuê — chỉ đăng nhập và làm việc trong tổ chức đó). Người dùng Platform (toàn hệ thống) không thuộc khách thuê nào. | `[REVIEW]` |
| `IAM-BR-021` | Tạo khách thuê mới luôn kèm tạo một tài khoản **quản trị khách thuê** (TenantAdmin, cấp Tenant). Tạo tổ chức mới luôn kèm tạo một tài khoản **quản trị tổ chức** (OrgAdmin, cấp Org, gắn đúng tổ chức vừa tạo) — để luôn có người vào dựng tiếp ngay sau khi tạo. | `[REVIEW]` |
| `IAM-BR-022` | Người vận hành nền tảng (**Admin**) quản lý được người dùng của mọi khách thuê và mọi tổ chức, nhưng phải **mở đúng khách thuê hoặc tổ chức** đó rồi mới xem và thao tác — không có một danh sách gộp người dùng của tất cả khách thuê cùng lúc. | `[REVIEW]` |
| `IAM-BR-023` | **TenantAdmin** mặc định quản lý người dùng **trong khách thuê của mình** (gồm người ở cấp Tenant và người ở mọi tổ chức trong khách thuê đó). Muốn quản lý người dùng ở **khách thuê con** hoặc **tổ chức thuộc khách thuê con**, phải được **cấp thêm quyền** tương ứng — mặc định không có quyền này. | `[REVIEW]` |
| `IAM-BR-024` | **OrgAdmin** chỉ quản lý người dùng **trong đúng tổ chức của mình** — không thấy và không thao tác được người dùng ở tổ chức khác hay người dùng cấp Tenant. | `[REVIEW]` |
| `IAM-BR-025` | Một người dùng có thể được gán **nhiều vai trò** cùng lúc. Quyền thực tế của người dùng là **hợp nhất (gộp)** quyền từ tất cả vai trò đã gán — không phải chỉ vai trò đầu tiên hay vai trò có cấp cao nhất. | `[REVIEW]` |
| `IAM-BR-026` | Người dùng gắn tối đa **một đơn vị** trên cây cơ cấu tổ chức (nếu khách thuê có dùng cơ cấu tổ chức) — không gắn được nhiều đơn vị cùng lúc. | `[REVIEW]` |
| `IAM-BR-027` | **Không xoá cứng** người dùng. Vô hiệu hoá (khoá tài khoản) là cách duy nhất để loại bỏ một người dùng khỏi hệ thống; dữ liệu và lịch sử thao tác của người dùng được giữ lại. | `[REVIEW]` |
| `IAM-BR-028` | Quản lý người dùng tuân theo **role governance**: người thao tác chỉ được tạo, sửa, khoá người dùng có cấp vai trò cao nhất **thấp hơn** cấp vai trò cao nhất của chính mình. Không thao tác được trên người dùng ngang cấp hoặc cao cấp hơn. | `[REVIEW]` |
| `IAM-BR-029` | Quản trị viên có thể: (1) **Tạo** tài khoản — nhập tên đăng nhập (duy nhất trong cùng tenant), email, mật khẩu, tên hiển thị; chọn phạm vi (cấp Tenant hoặc cấp Org) và gán vai trò. (2) **Xem** danh sách và chi tiết người dùng trong phạm vi mình quản lý. (3) **Sửa** thông tin người dùng (email, SĐT, tên hiển thị, vai trò, đơn vị tổ chức). (4) **Vô hiệu hoá** tài khoản (xoá mềm). Mọi thao tác tuân theo phạm vi quản lý (`IAM-BR-022`–`024`) và role governance (`IAM-BR-028`). | `[REVIEW]` |
