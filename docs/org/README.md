---
module: ORG
title: Organization
status: Draft
owner: BA
---

# Organization (ORG)

## Mô hình

- Tổ chức (Org) nằm trong một tenant. **Org sở hữu dữ liệu nghiệp vụ** (hoá đơn, nhân sự…); tenant chỉ quản lý Org và license.
- Mỗi Org thuộc đúng một tenant. Tenant muốn có dữ liệu riêng thì tạo Org cho chính mình.
- Org có cấp con (cha-con) trong cùng một tenant.
- Use case: Công ty A là tenant. A mở "Cửa hàng 1", "Cửa hàng 2" — mỗi cửa hàng là một Org, dữ liệu bán hàng thuộc Org. A muốn báo cáo nội bộ → tạo Org "Văn phòng A" trong chính tenant A.

```
Tenant: Công ty A
├── Org: Văn phòng A        ← A muốn dữ liệu riêng → tạo Org cho chính mình
├── Org: Cửa hàng 1         ← dữ liệu bán hàng của cửa hàng 1
└── Org: Cửa hàng 2         ← dữ liệu bán hàng của cửa hàng 2
```

Nếu A có chi nhánh (tenant con):

```
Tenant: Công ty A
├── Org: Văn phòng A
├── Tenant con: Chi nhánh X
│   ├── Org: Cửa hàng 1
│   └── Org: Cửa hàng 2
└── Tenant con: Chi nhánh Y
    └── Org: Kho hàng Y
```

## Features

| Thư mục | Mô tả | FR | UC | AC |
|---------|--------|----|----|-----|
| [org-provisioning](org-provisioning/) | Tạo tổ chức | FR-001 | UC-001, UC-006 | AC-001..010, 026..028, 034 |
| [org-editing](org-editing/) | Sửa thông tin tổ chức | FR-002 | UC-002, UC-006 | AC-011, 029, 030 |
| [org-locking](org-locking/) | Khoá / mở khoá tổ chức | FR-003, FR-004 | UC-003, UC-004, UC-006 | AC-012..019, 031..033 |
| [org-listing](org-listing/) | Xem danh sách tổ chức | FR-005 | UC-005, UC-007 | AC-020..022 |
| [org-profile](org-profile/) | Hồ sơ tổ chức | FR-006, FR-007 | UC-008, UC-009 | AC-023..025 |

## Việc còn mở

| # | Việc | Nguồn | Ghi chú |
|---|------|-------|---------|
| 1 | ~~AC đã viết xong; code site Tenant (`AppOrgController`) vẫn chưa có Create/Update/SetLock~~ — **đã code** (`AppOrgController.CreateAsync/UpdateAsync/SetLockAsync`, route `/app/orgs`), kèm UI site App (`/app/orgs` + menu "Organization"), unit test (12), autotest API (11) + E2E UI (smoke), WF-001 2026-12-01 | `ORG-BR-009`, `TEN-BR-010`, `TEN-BR-009` | ✅ hết nợ (doc-debt #6) |
| 2 | Đổi Org cha sau khi tạo — chưa rõ có cho phép không, chưa làm | `ORG-BR-010` | `TBD` |
| 3 | Module License (`LIC`) chưa có — Org cần license từ tenant | `TEN-BR-013` | doc-debt #5 |
| 4 | UC-007 (danh sách Tenant): phạm vi Org từ tenant con phụ thuộc quyền ở IAM (`DEC-REQ-005`), code chưa kiểm quyền | — | doc-debt #10 |
