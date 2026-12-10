---
module: BPF
title: Business Profile — hồ sơ doanh nghiệp
status: Draft
owner: BA
---

# Business Profile (BPF)

## Mô hình

- Mỗi đơn vị nghiệp vụ (Org, Tenant) có **một hồ sơ doanh nghiệp** (1:1): thông tin pháp lý, liên hệ, ngân hàng, người đại diện pháp luật — dùng trên hoá đơn, hợp đồng, báo cáo pháp lý.
- Hồ sơ doanh nghiệp cũng **gắn vào đơn vị trong cơ cấu tổ chức** (OrgUnit) theo quan hệ **1:1** — đây chính là **pháp nhân**. Đơn vị không gắn riêng → **thừa kế** hồ sơ từ đơn vị cha gần nhất trên cây phòng ban.
- Hồ sơ gồm **phần lõi** (18 trường, MST bắt buộc, duy nhất trong Org) và **khối mở rộng** (sản phẩm cụ thể thêm riêng).
- Chủ sở hữu hồ sơ:
  - `Org` — hồ sơ tổ chức (1:1, route `/app/org-profile`)
  - `Tenant` — hồ sơ khách thuê (1:1, chưa wiring — doc-debt)
  - **OrgUnit** — hồ sơ pháp nhân gắn vào đơn vị (1:1 + thừa kế từ cây, thay thế entity Legal Entity cũ trong OST)
- Hồ sơ chỉ **xem và sửa**, không có thao tác tạo riêng — lần lưu đầu tiên tạo hồ sơ luôn.
- Use case: Kế toán mở hồ sơ Org "Cửa hàng 1" để xem MST, người đại diện, số tài khoản ngân hàng; chỉ người có quyền mới sửa được.
- Quyết định: [DEC-REQ-010](../../memory/decision-log.md) (tách module + gom Legal Entity).

## Features

| Thư mục | Mô tả | BR | UC | FR | AC |
|---------|--------|----|----|----|----|
| [bpf-core](bpf-core/) | Phần lõi hồ sơ doanh nghiệp | BR-001…003, 006 | UC-001…003 | FR-001…003 | AC-001…011 | [sad.md](bpf-core/sad.md) |

## Việc còn mở

| # | Việc | Nguồn | Ghi chú |
|---|------|-------|---------|
| 1 | UC/FR/AC cho BPF — hiện nội dung đang nằm ở `docs/org/org-profile/` với ID `ORG-*`, cần viết lại với ID `BPF-*` | DEC-REQ-010 | doc-debt #14 |
| 2 | Owner=Tenant: code có sẵn `OrgProfileOwnerType.Tenant` nhưng chưa wiring (controller, route) | DEC-REQ-010 | doc-debt #14 |
| 3 | OrgUnit.businessProfileId: thay thế OrgUnit.legalEntityId — cần refactor entity + migration | DEC-REQ-010 | doc-debt #14 |
| 4 | Rename code `Platform.Modules.OrgProfile` → `Platform.Modules.BusinessProfile` (không gấp) | DEC-REQ-010 | khi có capacity |
| 5 | FE chưa tách: `modules/orgs/frontend/src/features/org/pages/OrgProfile/` vẫn nằm trong module `orgs` | DEC-REQ-010 | khi tách FE module |

## Nguồn gốc

Tách từ feature `org-profile` trong module ORG (DEC-REQ-010). Gom entity Legal Entity (OST) vào BPF — pháp nhân = hồ sơ doanh nghiệp có MST gắn vào đơn vị (DEC-REQ-010 bổ sung 2026-12-02).
