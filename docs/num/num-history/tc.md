---
kind: TC
module: NUM
feature: num-history
version: "—"
status: Draft
traces:
  tests:
    - NUM-AC-201
    - NUM-AC-202
    - NUM-AC-203
    - NUM-AC-204
    - NUM-AC-205
    - NUM-AC-206
    - NUM-AC-207
    - NUM-AC-208
    - NUM-AC-209
    - NUM-AC-210
---

# Test Cases — num-history (Lịch sử sinh số)

## 1. Mục đích

Test case cho [num-history/ac.md](ac.md), trace qua [num-history/fr.md](fr.md).

## 2. Danh mục test case

| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
|-------|----|-------|-------------------|-------|------|----------|--------------|------------|
| NUM-TC-201 | NUM-AC-201 | Ghi history khi mẫu bật | Row history với counter + context đúng | Integration | Happy | Must | `UnitTest/#NUM-TC-201` | 🔴 |
| NUM-TC-202 | NUM-AC-202 | Không ghi khi mẫu tắt | 0 row history sau cấp số | Integration | Happy | Must | `UnitTest/#NUM-TC-202` | 🔴 |
| NUM-TC-203 | NUM-AC-203 | Context đầy đủ trong ContextJson | JSON chứa tất cả key-value caller truyền | Integration | Happy | Must | `UnitTest/#NUM-TC-203` | 🔴 |
| NUM-TC-204 | NUM-AC-201 | History ghi atomic với counter | Guard fail → không có history row | Integration | Negative | Must | `UnitTest/#NUM-TC-204` | 🔴 |
| NUM-TC-205 | NUM-AC-204 | Danh sách phân trang | Trả đúng page size, tổng count | API | Happy | Must | `autotest/#NUM-TC-205` | 🔴 |
| NUM-TC-206 | NUM-AC-205 | Lọc theo khoảng thời gian | Chỉ trả row trong khoảng | API | Happy | Should | `autotest/#NUM-TC-206` | 🔴 |
| NUM-TC-207 | NUM-AC-206 | Tra cứu invoiceId = "X" | Trả đúng row khớp | API | Happy | Must | `autotest/#NUM-TC-207` | 🔴 |
| NUM-TC-208 | NUM-AC-206 | Tra cứu field không tồn tại | 0 kết quả, không lỗi | API | Boundary | Should | `autotest/#NUM-TC-208` | 🔴 |
| NUM-TC-209 | NUM-AC-207 | Tra cứu không trả row đã xoá mềm | 0 kết quả nếu row duy nhất đã xoá | API | Negative | Must | `autotest/#NUM-TC-209` | 🔴 |
| NUM-TC-210 | NUM-AC-208 | Soft delete thành công | IsDeleted = true, DeletedAt set | API | Happy | Must | `autotest/#NUM-TC-210` | 🔴 |
| NUM-TC-211 | NUM-AC-209 | Row đã xoá mềm hiện khi lọc "tất cả" | Danh sách có row với trạng thái "đã xoá" | API | Happy | Must | `autotest/#NUM-TC-211` | 🔴 |
| NUM-TC-212 | NUM-AC-210 | Không có API xoá cứng | Không tồn tại endpoint hard delete | API | Negative | Must | `autotest/#NUM-TC-212` | 🔴 |
| NUM-TC-213 | NUM-AC-201 | History lưu FormattedValue | Chuỗi format đầy đủ, không chỉ counter | Integration | Happy | Must | `UnitTest/#NUM-TC-213` | 🔴 |
| NUM-TC-214 | NUM-AC-208 | Soft delete row đã xoá lần 2 | Idempotent hoặc báo "đã xoá" | API | Boundary | Should | `autotest/#NUM-TC-214` | 🔴 |

## 3. Chi tiết test case

### NUM-TC-201 — Ghi history khi mẫu bật

- **Setup:** Mẫu `INVOICE`, HistoryEnabled = true, chuỗi chưa có.
- **Action:** Gọi `Next("INVOICE", context: { invoiceId: "abc", createdBy: "user-1" })`.
- **Assert:**
  - Counter = 1, FormattedValue đúng format.
  - 1 row trong NumberingHistory:
    - Counter = 1
    - FormattedValue = "HD-2026-00001" (theo format mẫu)
    - ContextJson chứa `invoiceId = "abc"` và `createdBy = "user-1"`
    - GeneratedAt ≈ now
    - IsDeleted = false

### NUM-TC-204 — Guard fail không ghi history

- **Setup:** Mẫu `INVOICE`, HistoryEnabled = true, có policy guard lastInvoiceDate < invoiceDate, state.lastInvoiceDate = "2026-12-05".
- **Action:** Gọi `Next("INVOICE", context: { invoiceDate: "2026-12-03" })` → guard fail.
- **Assert:**
  - Exception GuardException.
  - Counter không đổi.
  - 0 row mới trong NumberingHistory (transaction rollback).

### NUM-TC-207 — Tra cứu theo context field

- **Setup:** 3 row history: counter 41 (invoiceId="A"), counter 42 (invoiceId="B"), counter 43 (invoiceId="A").
- **Action:** `GET /history?key=INVOICE&contextField=invoiceId&contextValue=A`
- **Assert:**
  - Trả 2 row: counter 41 và 43.
  - Không trả counter 42.
