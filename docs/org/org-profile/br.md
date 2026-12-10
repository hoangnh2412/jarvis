---
kind: BR
module: ORG
feature: org-profile
---

# Business Rules — org-profile

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `ORG-BR-001` | **Không xoá Org.** Chỉ khoá hai mức, giống Tenant: *khoá ghi* — người dùng vẫn đăng nhập, chỉ xem; *khoá hẳn* — không đăng nhập được. Mức khoá thật của một Org = mức cao nhất giữa mức riêng của Org và mức khoá thật của tenant chứa nó (trên chuỗi tenant cha). Nếu Org có Org cha, mức khoá thật cũng tính chuỗi Org cha. Khoá Org cha → Org con khoá theo; mở khoá cha → con trở về mức riêng. | `[OK]` |
| `ORG-BR-008` | Mỗi Org có **một hồ sơ doanh nghiệp** — chi tiết 17 trường lõi, extension, và luật xem/sửa xem tại module **Business Profile** [`BPF-BR-001`](../../business-profile/bpf-core/br.md). Hồ sơ chỉ xem và sửa, không tạo riêng — lần lưu đầu tiên tạo luôn. Quyết định tách: [DEC-REQ-010](../../../memory/decision-log.md). | `[OK]` |

## Việc còn mở

- Nội dung chi tiết 17 trường, bảng giới hạn, và use case minh hoạ đã dời sang [`BPF-BR-001`](../../business-profile/bpf-core/br.md) (DEC-REQ-010).
- UC/FR/AC hiện vẫn dùng ID `ORG-*` — cần đánh lại `BPF-*` khi viết đầy đủ cho module BPF (doc-debt #14).
- Code đã đổi tên khớp tài liệu (2026-11-30): module `Platform.Modules.OrgProfile` (trước là `Platform.Modules.CompanyProfile`), bảng `org_profile` (trước `company_profile`). Build + test xanh.
