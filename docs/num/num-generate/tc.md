---
kind: TC
module: NUM
feature: num-generate
version: "—"
status: Draft
traces:
  tests:
    - NUM-AC-101
    - NUM-AC-102
    - NUM-AC-103
    - NUM-AC-104
    - NUM-AC-105
    - NUM-AC-106
    - NUM-AC-107
    - NUM-AC-108
    - NUM-AC-109
    - NUM-AC-110
    - NUM-AC-111
    - NUM-AC-112
    - NUM-AC-113
    - NUM-AC-114
    - NUM-AC-115
---

# Test Cases — num-generate (Cấp số tuần tự)

## 1. Mục đích

Test case cho [num-generate/ac.md](ac.md), trace qua [num-generate/fr.md](fr.md).

## 2. Danh mục test case

| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
|-------|----|-------|-------------------|-------|------|----------|--------------|------------|
| NUM-TC-101 | NUM-AC-101 | Cấp số lần đầu | Counter = 1, chuỗi đúng format | Unit | Happy | Must | `UnitTest/#NUM-TC-101` | 🔴 |
| NUM-TC-102 | NUM-AC-102 | Cấp số lần tiếp theo | Counter = previous + step | Unit | Happy | Must | `UnitTest/#NUM-TC-102` | 🔴 |
| NUM-TC-103 | NUM-AC-103 | Mẫu không tồn tại | Exception / 404 | Unit | Negative | Must | `UnitTest/#NUM-TC-103` | 🔴 |
| NUM-TC-104 | NUM-AC-103 | Mẫu đã vô hiệu hoá | Exception / 400 | Unit | Negative | Must | `UnitTest/#NUM-TC-104` | 🔴 |
| NUM-TC-105 | NUM-AC-104 | Concurrency — 10 request song song | 10 counter liên tiếp, không trùng | Integration | Concurrency | Must | `UnitTest/#NUM-TC-105` | 🔴 |
| NUM-TC-106 | NUM-AC-105 | Format placeholder YYYY MM DD | Chuỗi có ngày tháng đúng | Unit | Happy | Must | `UnitTest/#NUM-TC-106` | 🔴 |
| NUM-TC-107 | NUM-AC-106 | Format placeholder context (BRANCH) | Chuỗi có giá trị context | Unit | Happy | Must | `UnitTest/#NUM-TC-107` | 🔴 |
| NUM-TC-108 | NUM-AC-107 | Thiếu placeholder | Exception rõ tên placeholder | Unit | Negative | Must | `UnitTest/#NUM-TC-108` | 🔴 |
| NUM-TC-109 | NUM-AC-108 | SEQ:5 với counter 42 | "00042" | Unit | Happy | Must | `UnitTest/#NUM-TC-109` | 🔴 |
| NUM-TC-110 | NUM-AC-108 | SEQ:3 với counter 1234 | "1234" (không cắt) | Unit | Boundary | Must | `UnitTest/#NUM-TC-110` | 🔴 |
| NUM-TC-111 | NUM-AC-109 | Partition HN và SG counter riêng | Hai counter độc lập | Unit | Happy | Must | `UnitTest/#NUM-TC-111` | 🔴 |
| NUM-TC-112 | NUM-AC-110 | Không truyền partition | Dùng dãy chung (partition = "") | Unit | Happy | Must | `UnitTest/#NUM-TC-112` | 🔴 |
| NUM-TC-113 | NUM-AC-111 | Reset yearly — sang năm mới | Counter = 1, row mới | Integration | Happy | Must | `UnitTest/#NUM-TC-113` | 🔴 |
| NUM-TC-114 | NUM-AC-111 | Reset monthly — sang tháng mới | Counter = 1, row mới | Integration | Happy | Must | `UnitTest/#NUM-TC-114` | 🔴 |
| NUM-TC-115 | NUM-AC-112 | Không reset — dãy liên tục qua năm | Counter tiếp tục | Unit | Happy | Must | `UnitTest/#NUM-TC-115` | 🔴 |
| NUM-TC-116 | NUM-AC-113 | Guard pass — state cập nhật | Counter tăng, state mới | Integration | Happy | Must | `UnitTest/#NUM-TC-116` | 🔴 |
| NUM-TC-117 | NUM-AC-114 | Guard fail — counter không đổi | GuardException, counter giữ nguyên | Integration | Negative | Must | `UnitTest/#NUM-TC-117` | 🔴 |
| NUM-TC-118 | NUM-AC-114 | Guard fail — history không ghi | Không có row history | Integration | Negative | Must | `UnitTest/#NUM-TC-118` | 🔴 |
| NUM-TC-119 | NUM-AC-115 | Không có policy — cấp bình thường | Counter tăng, State = {} | Unit | Happy | Must | `UnitTest/#NUM-TC-119` | 🔴 |
| NUM-TC-120 | NUM-AC-101 | Step = 10 — counter tăng 10 | Counter lần đầu = 10, lần 2 = 20 | Unit | Happy | Should | `UnitTest/#NUM-TC-120` | 🔴 |
| NUM-TC-121 | NUM-AC-104 | Concurrency — cùng partition | Không trùng trong cùng partition | Integration | Concurrency | Must | `UnitTest/#NUM-TC-121` | 🔴 |
| NUM-TC-122 | NUM-AC-104 | Concurrency — khác partition | Không block lẫn nhau | Integration | Concurrency | Should | `UnitTest/#NUM-TC-122` | 🔴 |
| NUM-TC-123 | NUM-AC-101 | API HTTP — POST /next | 200, body đúng schema | API | Happy | Must | `autotest/#NUM-TC-123` | 🔴 |

## 3. Chi tiết test case — concurrency

### NUM-TC-105 — 10 request song song cùng chuỗi

- **Setup:** Mẫu `INVOICE`, step 1, chuỗi chưa có row.
- **Action:** Gửi 10 request `Next("INVOICE")` đồng thời (parallel tasks).
- **Assert:**
  - 10 response đều thành công.
  - 10 counter là {1, 2, 3, 4, 5, 6, 7, 8, 9, 10} (không trùng, không nhảy).
  - DB có 1 row sequence, counter = 10.

### NUM-TC-121 — Concurrency cùng partition

- **Setup:** Mẫu `INVOICE`, partition "HN".
- **Action:** 5 request `Next("INVOICE", partition: "HN")` đồng thời.
- **Assert:** 5 counter liên tiếp {1..5} cho partition HN.

### NUM-TC-122 — Khác partition không block

- **Setup:** Mẫu `INVOICE`, partition "HN" và "SG".
- **Action:** 5 request partition "HN" + 5 request partition "SG" đồng thời.
- **Assert:** HN có {1..5}, SG có {1..5}. Thời gian ≈ thời gian 5 request (không serialize cross-partition).
