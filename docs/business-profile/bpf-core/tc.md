---
kind: TC
module: BPF
feature: bpf-core
---

# Test Cases — bpf-core

| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
|---|---|---|---|---|---|---|---|---|
| `BPF-TC-001` | AC-001 | Xem hồ sơ Org đã có — 18 trường hiển thị | Response 200 với taxCode + 17 trường | BE/API | Happy | Must | `UnitTest/OrgProfile/OrgProfileTests.cs#Put_twice_upserts_single_row` | Pass |
| `BPF-TC-002` | AC-002 | Xem hồ sơ Org chưa có — trả null/rỗng | Response 200, body null hoặc trống | BE/API | Edge | Must | `UnitTest/OrgProfile/OrgProfileTests.cs#Get_before_put_returns_empty` | Pass |
| `BPF-TC-003` | AC-003 | Cập nhật lần đầu — upsert tạo hồ sơ | PUT → 200, GET trả lại data vừa nhập | BE/API | Happy | Must | `UnitTest/OrgProfile/OrgProfileTests.cs#Put_twice_upserts_single_row` | Pass |
| `BPF-TC-004` | AC-004 | Cập nhật hồ sơ đã có — sửa địa chỉ | PUT → 200, field đã đổi | BE/API | Happy | Must | `UnitTest/OrgProfile/OrgProfileTests.cs#Put_twice_upserts_single_row` | Pass |
| `BPF-TC-005` | AC-005 | Org khoá ghi → PUT bị chặn 403 | PUT → 403 hoặc BusinessException | BE/API | Negative | Must | `không tự động được: cần mock lock state — đề xuất: integration test` | |
| `BPF-TC-006` | AC-006 | TaxCode trống → reject 400 | PUT/POST → 400, error code 98705 | BE/API | Validation | Must | `UnitTest/OrgProfile/OrgProfileLimitsTests.cs#TaxCode_required_rejects_empty` | Pass |
| `BPF-TC-007` | AC-007 | Trường vượt giới hạn → reject 400 | PUT → 400, error message giới hạn | BE/API | Validation | Must | `UnitTest/OrgProfile/OrgProfileLimitsTests.cs#Too_long_field_is_rejected_before_store` | Pass |
| `BPF-TC-008` | AC-008 | Tạo pháp nhân — POST thành công | POST → 200, body có id + taxCode | BE/API | Happy | Must | `autotest/sample/tests/api/org-structure.spec.ts#legal entity` | Pass |
| `BPF-TC-009` | AC-009 | Đơn vị thừa kế hồ sơ từ cha | GET effective → hồ sơ cha khi đơn vị không gắn | BE/API | Happy | Should | `không tự động được: API effective chưa implement — đề xuất: khi có API` | |
| `BPF-TC-010` | AC-010 | Không có quyền sửa → reject 403 | PUT → 403 | BE/API | Negative | Must | `không tự động được: cần mock permission — đề xuất: integration test` | |
| `BPF-TC-011` | AC-011 | MST trùng trong Org → reject 400 | POST/PUT → 400, error code 98706 | BE/API | Validation | Must | `UnitTest/OrgProfile/OrgProfileLimitsTests.cs#TaxCode_duplicate` | Pass |
