---
kind: BR
module: IAM
feature: iam-auth
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `IAM-BR-001` | Hệ thống có **hai site**: site Platform (đội vận hành nền tảng) và site App (người dùng của khách thuê), gồm **hai vùng**: vùng quản trị tenant (không cần chọn tổ chức) và vùng làm việc theo tổ chức. Tài khoản của site này không dùng được ở site kia. | `[REVIEW]` |
| `IAM-BR-002` | Đăng nhập chỉ cần **tên đăng nhập và mật khẩu** — không chọn tenant hay tổ chức trên màn hình đăng nhập. Ở site App, hệ thống tự nhận diện tenant (và tổ chức, nếu có) theo **tên miền truy cập**. Ở site Platform không cần xác định tenant hay tổ chức. | `[REVIEW]` |
| `IAM-BR-003` | Mỗi tài khoản site App có đúng **một phạm vi đăng nhập**: thuộc **một tổ chức cụ thể** (tài khoản cấp Tổ chức) hoặc thuộc **tenant mà không gắn tổ chức nào** (tài khoản cấp Tenant). Xem cơ cấu tài khoản ở `IAM-BR-020` (feature `iam-users`). | `[REVIEW]` |
| `IAM-BR-004` | Tài khoản cấp Tenant đăng nhập vào **vùng quản trị tenant**; muốn làm việc trực tiếp trong một tổ chức thì phải **chuyển ngữ cảnh** (`IAM-BR-006`), không đăng nhập thẳng vào tổ chức. Muốn đăng nhập thẳng vào một tổ chức, tài khoản phải thuộc đúng tổ chức đó. | `[REVIEW]` |
| `IAM-BR-005` | Trong một phiên đăng nhập, người dùng có thể **chuyển ngữ cảnh làm việc** sang tổ chức khác, tenant con, hoặc tổ chức của tenant con — mà không cần đăng nhập lại — rồi quay lại phạm vi đăng nhập gốc bất kỳ lúc nào. | `[REVIEW]` |
| `IAM-BR-006` | Chuyển ngữ cảnh ra ngoài phạm vi đăng nhập gốc cần **quyền**: quyền "chuyển sang tenant con" cho vào **mọi** tenant con (không chọn riêng từng tenant); quyền "truy cập tổ chức của tenant con" cho mở thêm tổ chức bên trong tenant con đã vào. Tổ chức khác **trong cùng tenant đăng nhập gốc** luôn vào được, không cần quyền riêng. | `[REVIEW]` |
| `IAM-BR-007` | Khi làm việc ở ngữ cảnh phụ (tenant con / tổ chức của tenant con), quyền thao tác (được làm gì) vẫn lấy theo vai trò được gán tại **tenant đăng nhập gốc**, không đổi theo nơi đang làm việc. | `[REVIEW]` |
| `IAM-BR-008` | Kiểm trạng thái khoá tenant/tổ chức **sau khi** xác minh mật khẩu đúng — người chưa đăng nhập không dò được tenant/tổ chức có bị khoá hay không. | `[REVIEW]` |
| `IAM-BR-009` | Tenant/tổ chức bị **khoá ghi** → đăng nhập được, phiên ở chế độ **chỉ đọc**. Bị **khoá hẳn** → không đăng nhập được. | `[REVIEW]` |
| `IAM-BR-010` | Đăng nhập sai mật khẩu nhiều lần liên tiếp → **khoá tạm** tài khoản; hết thời gian khoá thì đăng nhập lại bình thường. Đăng nhập đúng → bộ đếm lỗi về 0. | `[REVIEW]` |
| `IAM-BR-011` | Cả hai site đều cấp kèm **phiên làm mới** (refresh) cùng lúc đăng nhập, dùng để lấy phiên truy cập mới mà không cần nhập lại mật khẩu. Phiên truy cập mang thông tin: **người dùng, site (Platform/App), tenant, tổ chức, chế độ đọc/ghi**. Phiên **của site nào chỉ gọi được API đúng site đó** — phiên Platform gọi API App → từ chối, và ngược lại. | `[REVIEW]` |
| `IAM-BR-012` | Hệ thống phải **thu hồi được phiên đăng nhập đang hoạt động**, buộc đăng nhập lại ngay cả khi phiên đó chưa hết hạn tự nhiên. Áp dụng khi: đổi mật khẩu, quản trị buộc đăng xuất, tài khoản bị khoá, hoặc người dùng tự đăng xuất một thiết bị. | `[REVIEW]` |
| `IAM-BR-013` | Người dùng xem được **danh sách phiên đăng nhập đang hoạt động** của chính mình (thiết bị, thời điểm) và chủ động kết thúc từng phiên từ xa. | `[REVIEW]` |
| `IAM-BR-014` | Quản trị có quyền phù hợp **buộc đăng xuất toàn bộ phiên** của một tài khoản khác. | `[REVIEW]` |
| `IAM-BR-015` | Giới hạn **số phiên đăng nhập đồng thời** cho một tài khoản theo cấu hình; vượt ngưỡng thì phiên cũ nhất tự động bị đăng xuất khi có phiên mới. | `[REVIEW]` |
| `IAM-BR-016` | Mật khẩu có **tuổi tối đa** theo cấu hình; quá hạn thì tài khoản bị yêu cầu đổi mật khẩu trước khi tiếp tục dùng hệ thống. | `[REVIEW]` |
| `IAM-BR-017` | Mật khẩu mới **không được trùng** với một số mật khẩu đã dùng gần nhất (chống tái dùng); số lượng ghi nhớ theo cấu hình. | `[REVIEW]` |
| `IAM-BR-018` | Bật/tắt áp dụng chính sách đổi mật khẩu định kỳ và chống tái dùng theo **từng tenant**; site Platform áp dụng theo cấu hình riêng của đội vận hành. Mật khẩu phải đáp ứng **chính sách độ mạnh** theo cấu hình: độ dài tối thiểu, yêu cầu chữ hoa, chữ thường, chữ số, ký tự đặc biệt. Chính sách độ mạnh cũng cấu hình được theo **từng tenant** (nguồn: cấu hình chung hoặc lưu trữ riêng tenant); site Platform áp dụng theo cấu hình chung. | `[REVIEW]` |
| `IAM-BR-019` | Hệ thống xác thực dùng **framework xác thực chung của Platform** (`Platform.Authentication`), hỗ trợ nhiều phương thức (JWT Bearer, API Key, HTTP Basic). Module IAM sử dụng JWT Bearer cho đăng nhập người dùng; phương thức khác (API Key, Basic) dành cho tích hợp máy-máy, không thuộc phạm vi đăng nhập người dùng. | `[REVIEW]` |
