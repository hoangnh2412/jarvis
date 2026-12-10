---
kind: BR
module: IAM
feature: iam-data-scope
---

**Tag đọc lại:** `[OK]` = đã confirm · `[REVIEW]` = chưa confirm / vừa đổi.

| ID | Luật | Tag |
|---|---|---|
| `IAM-BR-040` | Phân quyền = **kiểm RBAC (quyền hành động) AND kiểm ABAC (phạm vi dữ liệu)**. RBAC trả lời "được làm gì"; ABAC trả lời "được làm trên dữ liệu nào". Nếu RBAC từ chối → từ chối ngay, **không cần** kiểm ABAC. Hành động không cần giới hạn phạm vi (ví dụ: xem trạng thái hệ thống) thì chỉ kiểm RBAC. | `[REVIEW]` |
| `IAM-BR-041` | Mỗi **chính sách phạm vi** (Policy) gồm một hoặc nhiều **quy tắc** (PolicyRule), mỗi quy tắc là biểu thức `LeftOperand Operator RightOperand` (ví dụ: `Resource.OrgId == User.OrgId`). Kiểm ABAC theo **ba tầng**: (1) nhiều quy tắc **trong cùng một chính sách** là quan hệ **OR** theo đúng thứ tự khai báo (thoả một quy tắc là đủ); (2) nhiều chính sách **gán cho cùng một vai trò** là quan hệ **AND** (phải thoả tất cả chính sách đã gán); (3) người dùng có **nhiều vai trò** → mỗi vai trò tạo một **đường** (path) kiểm riêng theo (1) và (2), **một đường đạt** là cho phép (quan hệ **OR** giữa các vai trò). | `[REVIEW]` |
| `IAM-BR-042` | **Operand** (toán hạng) chỉ được lấy từ danh sách trắng (whitelist) do hệ thống khai báo: `Resource.*` (thuộc tính của dữ liệu đang thao tác) và `User.*` (thuộc tính của người đang thao tác). Không dùng operand tuỳ ý. | `[REVIEW]` |
| `IAM-BR-043` | **Operator** (phép so sánh) chỉ từ danh sách trắng: `==`, `!=`, `>`, `>=`, `<`, `<=`, `IN`, `StartsWith`. | `[REVIEW]` |
| `IAM-BR-044` | Ở giai đoạn này, quản trị viên chỉ **gán / bỏ** chính sách phạm vi cho vai trò từ danh sách **chính sách chuẩn (seed)** có sẵn — **không tạo chính sách mới hay tự biên tập quy tắc qua giao diện quản trị**. Cần một điều kiện phạm vi mới ngoài danh sách chuẩn thì phải yêu cầu đội phát triển bổ sung bằng mã nguồn. | `[REVIEW]` |
| `IAM-BR-045` | Hệ thống cung cấp **bảy chính sách chuẩn**, đáp ứng phần lớn nghiệp vụ: **SameTenant** (cùng khách thuê), **SameOrg** (cùng tổ chức), **SameOrganizationalUnit** (cùng đơn vị trong cơ cấu tổ chức), **SameLegalEntity** (cùng pháp nhân), **WithinOuSubtree** (trong phạm vi đơn vị và các đơn vị con theo cây cơ cấu tổ chức), **OwnerOnly** (chỉ dữ liệu tự tạo), **ApproveLimit** (trong hạn mức phê duyệt được giao). | `[REVIEW]` |
| `IAM-BR-046` | Khi tạo một bản ghi dữ liệu mới, hệ thống **tự động gắn** (auto-stamp) khách thuê, tổ chức và người tạo của bản ghi đó theo đúng phạm vi của người đang thao tác — người dùng không tự nhập các thông tin này. Sau khi tạo, **không được sửa** các thông tin phạm vi này sang một khách thuê hoặc tổ chức khác. | `[REVIEW]` |
| `IAM-BR-047` | Chỉ **Admin toàn hệ thống** (có quyền toàn quyền và không gắn chính sách phạm vi nào) mới bỏ qua kiểm ABAC — thấy mọi dữ liệu toàn hệ thống. **TenantAdmin** (toàn quyền + SameTenant) và **OrgAdmin** (toàn quyền + SameOrg) vẫn phải qua kiểm ABAC — chỉ thấy dữ liệu trong phạm vi của mình. | `[REVIEW]` |
| `IAM-BR-048` | Khi **đọc danh sách** dữ liệu, hệ thống tự động **lọc** kết quả theo phạm vi người dùng (data scope filter) trước khi trả về — không tải toàn bộ rồi lọc sau. Khi **thao tác trên một bản ghi**, hệ thống kiểm phạm vi trước khi cho phép — bản ghi ngoài phạm vi trả lỗi "không tìm thấy". | `[REVIEW]` |
| `IAM-BR-050` | Chính sách phạm vi phải **hợp lệ** khi lưu: mã đúng định dạng (chữ hoa, số, gạch dưới), toán hạng có trong danh sách trắng, phép so sánh có trong danh sách trắng. Lưu chính sách không hợp lệ → hệ thống từ chối ngay. | `[REVIEW]` |
