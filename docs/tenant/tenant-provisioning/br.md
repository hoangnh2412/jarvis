---
kind: br
module: TEN
feature: tenant-provisioning
status: draft
---

## 1. Mô hình

- Nền tảng (ví dụ Jarvis cung cấp ERP SaaS) có nhiều **tenant**. Tenant là doanh nghiệp phân phối dịch vụ: tự dùng hoặc bán lại.
- Tenant có **tenant con** là chi nhánh / đại lý. Ví dụ: Doanh nghiệp A là tenant; X, Y là chi nhánh của A.
- Tenant (A, X, Y) **không sở hữu dữ liệu nghiệp vụ**. Tenant quản lý các **Org** bên trong mình và **license** cấp cho từng Org.
- **Org mới sở hữu dữ liệu** (hoá đơn, nhân sự…). A, X, Y cần dữ liệu riêng thì tạo một Org cho chính mình trong tenant đó.
- Người của tenant làm việc ở **site Tenant**. Đăng nhập **không bắt buộc chọn Org**. Chưa chọn Org → khu quản lý tenant (chi nhánh, Org, license, người dùng) — không có dữ liệu nghiệp vụ. Chọn một Org (đổi được trong phiên) → khu làm việc của Org, thấy dữ liệu nghiệp vụ của Org đó. Tài khoản quản trị tenant không gắn Org nào vẫn đăng nhập được, chỉ dùng khu quản lý tenant.

## 2. Luật

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `TEN-BR-001` | Mỗi tenant có **mã duy nhất** trong toàn nền tảng và một tên hiển thị. Mã không đổi sau khi tạo. | `[OK]` |
| `TEN-BR-002` | Tenant có **tối đa một tenant cha**; không tạo vòng (con không được làm cha của tổ tiên). Tenant không có cha là tenant gốc; có thể có nhiều tenant gốc. | `[OK]` |
| `TEN-BR-004` | Tạo tenant **luôn kèm tài khoản quản trị đầu tiên** của tenant đó. | `[OK]` |
| `TEN-BR-008` | **Không tạo** tenant con / Org dưới tenant đang **khoá ghi hoặc khoá hẳn**. | `[OK]` |
| `TEN-BR-010` | **Quản trị tenant tự tạo tenant con và Org** trong nhánh của mình. Đội vận hành (site Platform) tạo được ở mọi nhánh. | `[OK]` |
| `TEN-BR-011` | Thông tin cơ bản của tenant: mã, tên, cha, trạng thái khoá. Thông tin mở rộng lưu ở **metadata** (danh sách trường); tên, ý nghĩa, kiểu dữ liệu từng trường do **Cài đặt** (`SET`) định nghĩa. | `[OK]` |
| `TEN-BR-013` | Tenant **cấp license cho Org** của mình. Nội dung license: module `LIC` (làm sau). | `[OK]` |

## 3. Use case minh hoạ

- `[OK]` Jarvis mở tenant "Doanh nghiệp A" kèm admin A (`TEN-BR-004`). Admin A mở chi nhánh X, Y (`TEN-BR-010`), tạo Org "Cửa hàng 1", "Cửa hàng 2" trong X và cấp license ERP cho từng cửa hàng (`TEN-BR-013`). A muốn chạy ERP cho văn phòng của chính mình → tạo Org "Văn phòng A" trong tenant A (`TEN-BR-003`).
- `[OK]` Jarvis **khoá ghi** tenant A vì chậm thanh toán → mọi người dùng của X, Y và các cửa hàng vẫn đăng nhập và xem, không sửa được (`TEN-BR-005`, `TEN-BR-006`). A thanh toán, Jarvis mở khoá → bình thường ở lần đăng nhập sau (`TEN-BR-007`).
- `[OK]` Kế toán Lan của A cần lập chứng từ cho Cửa hàng 1 (thuộc X): chọn chi nhánh X rồi Org "Cửa hàng 1" — cần vai trò của Lan có đủ quyền "chuyển tenant" và "chuyển org" (`TEN-BR-009`), rồi vẫn chỉ làm được việc vai trò Kế toán cho phép. Lan không chuyển được sang tenant B (không phải con của A).
- `[OK]` Admin X định mở Org mới khi X đang bị khoá ghi → bị từ chối (`TEN-BR-008`).

## 4. Việc còn mở

| # | Việc còn thiếu | Luật liên quan | Ghi chú |
|---|-----------------|-----------------|---------|
| 1 | Module IAM chưa có DOC-04 — chưa có chỗ viết nội dung thật của luật đổi ngữ cảnh | `TEN-BR-009` | doc-debt #8 |
| 3 | Cơ chế metadata (trường do Cài đặt định nghĩa) chưa có code; trường cụ thể của tenant vẫn `TBD` chờ yêu cầu đầu tiên | `TEN-BR-011` | doc-debt #7 |
| 4 | Module License (`LIC`) chưa có DOC, chưa có code | `TEN-BR-013` | doc-debt #5 |
| 5 | ADR `realm-scope-lock` D2 giả định đăng nhập App/Tenant bắt buộc có org claim — lạc hậu so với "chọn Org không bắt buộc" (mục 1); cần ADR bổ sung (SA) trước khi code site Tenant 2 khu | Mục 1 (mô hình site) | doc-debt #9 |

> `TEN-BR-010` (tự tạo chi nhánh/Org) và `TEN-BR-014` (tự khoá chi nhánh con) đã code — xem `doc-debt.md` #6, #11 (đã đánh dấu hết nợ).
