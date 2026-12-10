# Tenant Module

Module quản lý tenant — cấu trúc tenant/chi nhánh/Org, khoá/mở khoá, chuyển ngữ cảnh.

## Features

| Feature | Mô tả | FR |
|---------|-------|----|
| [tenant-provisioning](tenant-provisioning/) | Tạo tenant gốc và chi nhánh (tenant con) | TEN-FR-001 |
| [tenant-org-provisioning](tenant-org-provisioning/) | Tạo Org trong tenant | TEN-FR-002 |
| [tenant-locking](tenant-locking/) | Khoá / mở khoá tenant (ghi hoặc hẳn) | TEN-FR-003 |
| [tenant-context-switch](tenant-context-switch/) | Chuyển ngữ cảnh sang tenant con / Org | TEN-FR-004 |
| [tenant-listing](tenant-listing/) | Xem danh sách & chi tiết tenant | TEN-FR-005 |

## Cấu trúc tài liệu

Mỗi feature ở trên chứa các file theo `kind` (khai trong frontmatter):

| File | Kind | Nội dung |
|------|------|----------|
| `br.md` | Business Rules | Luật nghiệp vụ |
| `fr.md` | Functional Requirements | Chức năng (SRS) |
| `uc.md` | Use case | Luồng chính / luồng lỗi |
| `ac.md` | Acceptance Criteria | Gherkin, trace FR + BR |

Không phải feature nào cũng có đủ 4 file — `tenant-context-switch` chưa có `ac.md` (chờ IAM), `tenant-listing` chưa có `uc.md` (chưa có UC riêng). Xem bảng Features ở trên và mục "Việc còn mở chung".

## Việc còn mở chung

- UC-004 (cấp license): luồng lỗi và chi tiết cấp phát `TBD` — chờ module `LIC` (doc-debt #5).
- FR-004 (chuyển ngữ cảnh): AC chưa viết — logic thuộc IAM, chờ IAM DOC-04 (doc-debt #8, #10).
- FR-005: chưa có UC riêng — bổ sung `TEN-UC-008` khi có yêu cầu cụ thể.
- Metadata mở rộng (`TEN-BR-011`): chưa có FR, chờ yêu cầu đầu tiên (doc-debt #7).
