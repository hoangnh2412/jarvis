---
kind: BR
module: IAM
feature: iam-roles
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `IAM-BR-030` | Có hai loại vai trò: **Vai trò hệ thống** (System Role — Admin, TenantAdmin, OrgAdmin, cấp cố định lần lượt 1000 / 900 / 800) và **Vai trò nghiệp vụ** (Business Role — quản trị viên tự tạo thêm, ví dụ Director, CFO, Sales Manager). Hệ thống giữ cố định **3 vai trò hệ thống**, chưa cần mở rộng thêm. | `[REVIEW]` |
| `IAM-BR-031` | Vai trò hệ thống **bất biến**: không đổi tên, không đổi cấp, không thêm/bớt quyền hay chính sách phạm vi, không xoá. **Admin** là vai trò toàn quyền duy nhất — có mọi quyền và **không gắn chính sách phạm vi dữ liệu nào** (không bị giới hạn phạm vi dữ liệu). **TenantAdmin** và **OrgAdmin**, dù là vai trò hệ thống, vẫn **bị giới hạn phạm vi dữ liệu** như vai trò nghiệp vụ (mặc định theo đúng khách thuê / tổ chức của chính mình). | `[REVIEW]` |
| `IAM-BR-032` | Vai trò nghiệp vụ **thuộc về một khách thuê hoặc một tổ chức cụ thể** — tạo trong phạm vi nào thì chỉ dùng được trong phạm vi đó, không dùng chung giữa các khách thuê hoặc tổ chức khác nhau. | `[REVIEW]` |
| `IAM-BR-033` | **Role governance** — cấp bậc: mỗi vai trò có một cấp (RoleLevel). Người thao tác chỉ được tạo/sửa/xoá vai trò có cấp **thấp hơn** cấp cao nhất của chính mình (strictly lower). Cấp hệ thống: Admin = 1000, TenantAdmin = 900, OrgAdmin = 800; vai trò nghiệp vụ mặc định = 100 (có thể chỉnh, miễn thấp hơn cấp người tạo). | `[REVIEW]` |
| `IAM-BR-034` | **Permission** (quyền) = hành động được phép làm (RBAC). Gán cho vai trò; người dùng thừa hưởng permission từ mọi vai trò đã gán cho mình. | `[REVIEW]` |
| `IAM-BR-035` | **Permission catalog** (danh mục quyền) khai báo sẵn ở **mức toàn hệ thống**, tách riêng nhóm quyền dành cho **site Platform** và nhóm quyền dành cho **site App**. Quyền được **nạp từ mã nguồn** (seed) lúc hệ thống khởi động — không tạo, sửa, xoá quyền từ giao diện. | `[REVIEW]` |
| `IAM-BR-036` | **Policy** (chính sách phạm vi dữ liệu) = điều kiện xác định được thao tác trên dữ liệu nào (ABAC). Gán cho vai trò; chi tiết về chính sách xem ở feature `iam-data-scope`. | `[REVIEW]` |
| `IAM-BR-037` | Khi tạo vai trò nghiệp vụ, hệ thống gợi ý **bộ mẫu vai trò** (ví dụ: mẫu Kế toán, mẫu Kinh doanh — mỗi mẫu có sẵn permission và policy phù hợp) để quản trị viên chọn làm điểm khởi đầu. Chọn mẫu chỉ là **gợi ý**; quản trị viên vẫn chỉnh sửa tự do sau khi tạo. | `[REVIEW]` |
| `IAM-BR-038` | Người thao tác chỉ được **gán cho vai trò những permission và policy mà chính mình đang có** — không tự leo thang quyền. Khi **bỏ** một policy khỏi vai trò, hệ thống **chặn** nếu việc bỏ đó khiến phạm vi dữ liệu của vai trò **vượt rộng hơn** phạm vi hiện có của người thao tác (ví dụ: người chỉ có phạm vi trong tổ chức của mình không được bỏ chính sách giới hạn theo tổ chức khỏi một vai trò khác, vì sẽ khiến vai trò đó nhìn thấy dữ liệu ngoài tổ chức). | `[REVIEW]` |
| `IAM-BR-039` | Quản trị viên có thể: (1) **Tạo** vai trò nghiệp vụ trong tenant hoặc org mình quản lý. (2) **Xem** danh sách và chi tiết vai trò (gồm vai trò hệ thống và nghiệp vụ). (3) **Sửa** tên, cấp của vai trò nghiệp vụ. (4) **Xoá** vai trò nghiệp vụ không còn dùng. (5) **Gán / bỏ permission** cho vai trò nghiệp vụ — chỉ gán permission mình đang có. (6) **Gán / bỏ policy** cho vai trò nghiệp vụ — chặn nới rộng phạm vi. Người dùng bất kỳ có thể (7) **xem quyền** (permission) đang có của mình. Mọi thao tác trên vai trò tuân theo role governance (`IAM-BR-033`) và vai trò hệ thống bất biến (`IAM-BR-031`). | `[REVIEW]` |
