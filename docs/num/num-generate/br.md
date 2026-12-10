---
kind: BR
module: NUM
feature: num-generate
version: "—"
status: Draft
---

# Business Rules — num-generate (Cấp số tuần tự)

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm. Mục chưa có tag coi như `[REVIEW]`.

## 1. Mục đích & phạm vi

- Cấp số tuần tự cho phần mềm nghiệp vụ khi cần mã/số hiệu: hoá đơn, hợp đồng, mã nhân viên, phiếu nhập kho…
- Phần mềm gọi **một** dịch vụ duy nhất (Numbering) — không tự sinh số bằng cách khác.
- Numbering chỉ cấp số — không biết bản ghi là nháp hay chính thức, không quản trạng thái bản ghi.

## 2. Danh mục quy tắc

| ID | Luật | Tag |
|---|---|---|
| `NUM-BR-101` | **Một đầu vào duy nhất.** Mọi phần mềm trên Platform gọi chung Numbering để lấy số. Không có phần mềm nào tự sinh số riêng. Điều này đảm bảo format nhất quán, dãy số kiểm soát được, và admin quản lý tập trung. | `[OK]` |
| `NUM-BR-102` | **Phạm vi chuỗi số.** Mỗi bộ (khách thuê, tổ chức, mẫu số) có dãy số riêng. Ngoài ra, cùng mẫu số có thể tách dãy theo **đơn vị** (chi nhánh, phòng ban) — mỗi đơn vị giữ dãy số độc lập, không trộn. Use case: Công ty A có chi nhánh Hà Nội và Sài Gòn. Cả hai dùng mẫu `INVOICE` nhưng mỗi chi nhánh đánh số từ 1 — hai dãy riêng. | `[OK]` |
| `NUM-BR-103` | **Số duy nhất.** Trong cùng một dãy, mỗi số chỉ cấp **một lần duy nhất**. Hai lần gọi cùng lúc không bao giờ nhận cùng một số. | `[OK]` |
| `NUM-BR-104` | **Không nhảy số.** Số tăng liên tục theo bước nhảy đã cấu hình (mặc định +1). Không có lỗ hổng giữa hai số liên tiếp trong điều kiện bình thường. | `[OK]` |
| `NUM-BR-105` | **Không huỷ, không xoá số.** Số đã cấp không thu hồi, không xoá khỏi dãy. Nếu bản ghi bị huỷ (vd. hoá đơn huỷ), phần mềm đánh dấu huỷ trên bản ghi đó — số vẫn tồn tại trong dãy. Use case: Hoá đơn số 42 bị huỷ → phần mềm hoá đơn ghi trạng thái "huỷ" trên hoá đơn 42. Dãy số vẫn là …41, 42, 43… — Numbering không biết 42 đã huỷ. | `[OK]` |
| `NUM-BR-106` | **Reset theo chu kỳ.** Mẫu số có thể cấu hình reset: không reset (dãy liên tục mãi), hoặc reset theo năm / quý / tháng. Khi sang chu kỳ mới, dãy bắt đầu lại từ 1. Thời điểm chuyển chu kỳ tính theo múi giờ của khách thuê (cấu hình trong Cài đặt); chưa cấu hình thì dùng UTC. Use case: Mẫu `HD-{YYYY}-{SEQ:5}` reset theo năm. Tháng 12/2026: HD-2026-00042. Sang tháng 1/2027: HD-2027-00001. | `[OK]` |
| `NUM-BR-107` | **Không quản trạng thái bản ghi.** Numbering chỉ cấp số. Nó không biết bản ghi là nháp, chính thức, đang xử lý hay đã huỷ — đó là việc của phần mềm gọi nó. Use case: Phần mềm hoá đơn tạo bản nháp, gọi Numbering lấy số 43. Nháp trở thành chính thức hay bị huỷ — Numbering không cần biết. | `[OK]` |
| `NUM-BR-108` | **Mở rộng logic qua hook.** Phần mềm nghiệp vụ có thể gắn thêm điều kiện kiểm tra khi cấp số — ví dụ: ngày hoá đơn phải lớn hơn ngày hoá đơn cuối cùng (quy định pháp lý số và ngày tăng dần). Điều kiện này chạy **cùng lúc** với việc tăng số, đảm bảo không có kẽ hở. Nếu điều kiện không thoả → không cấp số, báo lỗi. Use case: Hoá đơn ngày 05/12 được cấp số 42. Người dùng tạo hoá đơn ngày 03/12 (trước ngày cuối) → Numbering từ chối cấp số, báo "ngày hoá đơn phải sau 05/12". | `[OK]` |

## 3. Ngoài phạm vi

- Trạng thái bản ghi (nháp / chính thức / huỷ) → phần mềm nghiệp vụ.
- Nhật ký kiểm toán (audit log) → module AUD (nếu có).
- Số do bên ngoài cấp (vd. mã số thuế cơ quan thuế cấp trên hoá đơn điện tử) → không qua Numbering.
- Quản lý mẫu số (tạo/sửa/xoá template) → feature [num-template](../num-template/br.md).
- Lịch sử sinh số (tra cứu, xoá mềm) → feature [num-history](../num-history/br.md).

## 4. Nhật ký thay đổi

_(chưa có — tài liệu mới)_
