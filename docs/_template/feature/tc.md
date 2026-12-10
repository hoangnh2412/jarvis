---
id: "{MOD}-TC-NNN"
kind: TC
module: "{MOD}"
feature: "{feature-slug}"
version: 0.1.0
status: draft
traces:
  tests:
    - "{MOD}-AC-NNN"
---

# {MOD}-TC-NNN — {Tên bộ test case}

> Khung feature theo DOC-16 (`DOC-16-test-strategy.md` trong thư mục templates của minipower). Vai viết: `quality-control`. Mỗi AC có test tự động; ca không tự động được → ghi lý do. Cột catalog, Layer / Path / Priority: `docs/_governance/business-glossary.md`. Cột `AC` nối TC → AC trong doc-graph (cạnh `tests`).

## 1. Mục đích

_(điền — trace `fr.md`, `ac.md` cùng feature)_

## 2. Danh mục test case

| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
|-------|----|-------|-------------------|-------|------|----------|--------------|------------|
| {MOD}-TC-NNN | {MOD}-AC-NNN | | | E2E | Happy | Must | `autotest/…#{MOD}-TC-NNN` | |

## 3. Chi tiết test case ▸ full

_(điền)_

## 4. Ma trận truy vết

_(doc-graph sinh chuỗi AC → TC — không chép tay)_

## 5. Phương pháp kiểm thử ▸ full

_(điền)_

## 6. Môi trường kiểm thử ▸ full

_(điền)_

## 7. Mức độ nghiêm trọng lỗi ▸ full

_(theo `docs/_governance/business-glossary.md` §9)_

## 8. Nhật ký thay đổi ▸ full

_(sửa tại chỗ, tăng `version`)_

## 9. Phê duyệt ▸ full

_(người duyệt + thời gian duyệt ghi ở bước `review` của workflow)_
