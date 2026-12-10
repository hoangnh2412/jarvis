---
kind: UC
module: NUM
feature: num-generate
version: "—"
status: Draft
---

# Use Cases — num-generate (Cấp số tuần tự)

## 1. Danh mục tác nhân

| Actor | Tên | Mô tả | Loại |
|-------|-----|-------|------|
| Phần mềm nghiệp vụ | Module caller | Phần mềm xây trên Platform cần mã/số hiệu (hoá đơn, hợp đồng…) | Primary |
| Hệ thống | Numbering | Tăng counter, kiểm tra guard, format chuỗi | System |
| Module SET | Cài đặt | Cung cấp múi giờ của khách thuê | Secondary |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace BR |
|-------|-----|-------------|----------|----------|
| NUM-UC-101 | Cấp số mới | Phần mềm nghiệp vụ | Must | NUM-BR-101..108 |

## 3. Đặc tả use case

### NUM-UC-101 — Cấp số mới `[OK]`

- **Actor:** Phần mềm nghiệp vụ (gọi qua code hoặc API)
- **Mục đích:** Lấy số tuần tự tiếp theo cho một bản ghi mới (hoá đơn, hợp đồng, mã nhân viên…).
- **Tiền điều kiện:** Mẫu số đã tồn tại và đang hoạt động trong tổ chức.

**Luồng chính:**

1. Phần mềm gọi Numbering với: khoá mẫu số (vd. `INVOICE`), đơn vị nếu cần tách dãy (vd. mã chi nhánh), và thông tin đi kèm (vd. mã hoá đơn, ngày, người tạo).
2. Numbering tìm mẫu số theo khoá trong tổ chức đang làm việc.
3. Numbering xác định chu kỳ hiện tại (theo múi giờ khách thuê từ Cài đặt, hoặc UTC nếu chưa cấu hình).
4. Nếu chuỗi (mẫu + chu kỳ + đơn vị) chưa có → tạo mới, counter bắt đầu từ 1.
5. Nếu chuỗi đã có → tăng counter theo bước nhảy.
6. Nếu mẫu có hook: kiểm tra điều kiện (vd. ngày hoá đơn tăng dần). Điều kiện thoả → cập nhật trạng thái hook. Không thoả → báo lỗi, không cấp số.
7. Numbering điền placeholder vào format → trả chuỗi kết quả (vd. `HD-HN-2026-00042`).
8. Nếu mẫu bật lịch sử → ghi bản ghi lịch sử kèm toàn bộ thông tin đi kèm.

**Ngoại lệ:**

- Mẫu không tồn tại hoặc đã vô hiệu hoá → lỗi "Mẫu số không hợp lệ".
- Format có placeholder mà phần mềm không truyền giá trị → lỗi "Thiếu giá trị cho placeholder {X}".
- Hook guard fail (vd. ngày hoá đơn không tăng dần) → lỗi cụ thể do hook quy định.
- Hai lần gọi cùng lúc cùng chuỗi → hệ thống xếp hàng, mỗi lần nhận số khác nhau (không trùng).

**Use case 1 — Đơn giản:** Phần mềm hoá đơn gọi `INVOICE` → nhận `HD-2026-00043`.

**Use case 2 — Tách dãy:** Phần mềm gọi `INVOICE` cho chi nhánh Hà Nội → `HD-HN-2026-00012`. Gọi cho chi nhánh Sài Gòn → `HD-SG-2026-00008`. Hai dãy riêng.

**Use case 3 — Reset:** Mẫu `INVOICE` reset theo năm. Cuối 2026: `HD-2026-00099`. Đầu 2027: `HD-2027-00001`.

**Use case 4 — Hook guard:** Mẫu `INVOICE` yêu cầu ngày hoá đơn tăng dần. Hoá đơn cuối ngày 05/12. Tạo hoá đơn ngày 03/12 → Numbering từ chối.
