# CAT — Danh mục (Catalog)

Module danh mục dùng chung cho toàn bộ hệ thống: nhóm (CatalogGroup) và mục (CatalogItem), phân cấp 3 tầng scope (System / Tenant / Org), hỗ trợ override (ghi đè) và phân cấp cha-con.

| Status | Owner |
|--------|-------|
| Draft  | BA    |

## Features

| Folder | Tên | BR | UC | FR | AC | TC |
|--------|-----|----|----|----|----|-----|
| [cat-management](cat-management/) | Quản lý nhóm và mục | ✅ | ✅ 5 UC | ✅ 6 FR | ✅ 14 AC | ✅ 20 TC |
| [cat-override](cat-override/) | Override và tuỳ chỉnh | ✅ | ✅ 3 UC | ✅ 3 FR | ✅ 11 AC | ✅ 14 TC |
| [cat-query](cat-query/) | Truy vấn effective | ✅ | ✅ 1 UC | ✅ 1 FR | ✅ 3 AC | ✅ 6 TC |
| [cat-seed](cat-seed/) | Dữ liệu mặc định | ✅ | — | ✅ 1 FR | ✅ 1 AC | ✅ 4 TC |

| File | Tên | Status |
|------|-----|--------|
| [sad.md](sad.md) | Thiết kế kỹ thuật module (CAT-CMP-001) | ✅ Draft |

## Quyết định kiến trúc

[ADR 2026-12-04 — Module Danh mục dùng chung](../_shared/adr/2026-12-04_platform_catalog-module.md): 30 bài toán thiết kế + 5 edge case, chốt trong phiên 2026-12-03/04. Các quyết định chính:

- **2 bảng chung** CatalogGroup + CatalogItem (không bảng riêng per loại)
- **Override (shadow):** Org/Tenant tạo mục cùng mã ở scope thấp hơn → consumer nhận Id bản gốc, data từ tầng gần nhất → FK stable vĩnh viễn
- **Phân cấp kết hợp:** inter-group (nhóm cha-con, 1 cấp) + intra-group (mục cha-con trong nhóm, không giới hạn)
- **Consumer Contracts:** in-process DI (`ICatalogReader`), không gọi API REST giữa module
- **API chung:** `/api/v1/catalogs/{groupCode}/items` — deprecate API riêng OST cũ
- **Cache per-org**, invalidate khi admin sửa
- **Clean cut migration:** xoá 4 bảng entity cũ (JobTitle, JobGrade, JobPosition, OrgUnitType), tạo 2 bảng mới, seed qua EF migration
- **Không backward-compatible** — code hiện tại sửa theo logic mới, dữ liệu cũ xoá seed lại

## Mô hình nghiệp vụ

- **Nhóm danh mục** (CatalogGroup): phân loại — Chức danh, Chức vụ, Ngạch, Bậc, Loại đơn vị…
- **Mục danh mục** (CatalogItem): giá trị cụ thể trong nhóm — Kỹ sư, Trưởng phòng, G3 Senior, Bậc 2…
- **3 tầng scope**: System (dùng chung hệ thống) → Tenant (dùng chung tenant) → Org (riêng org). Mọi tầng tạo được nhóm và mục. Tenant con không kế thừa tenant cha.
- **Override (ghi đè):** Org/Tenant tạo mục cùng mã ở scope thấp hơn → đổi tên, ẩn, vô hiệu hoá, đổi vị trí cây. Xoá override = quay lại mặc định.
- **Nhóm cha-con (inter-group):** Bậc thuộc Ngạch — mỗi bậc bắt buộc trỏ về một ngạch. Chỉ 1 cấp.
- **Mục cha-con (intra-group):** TGĐ > GĐ > Trưởng phòng > Nhân viên. Không giới hạn. Có thể kết hợp cả hai.
- **Metadata** JSON mở rộng — module Catalog lưu trữ, module Setting khai báo schema, module tiêu thụ parse.
- **Extension field** (Icon, Color…) — bảng riêng tại module tiêu thụ, không nằm trong bảng Catalog.
- **Mục đã sử dụng** không xoá — chỉ vô hiệu hoá hoặc ẩn.

## Nhóm seed mặc định

| Group code | Tên | parentGroupCode | Ghi chú |
|---|---|---|---|
| `JOB_TITLE` | Chức danh | — | Kỹ sư, Kế toán viên… |
| `JOB_POSITION` | Chức vụ | — | TGĐ > GĐ > Trưởng phòng… (cha-con nội bộ) |
| `JOB_GRADE` | Ngạch | — | G1, G2, G3… |
| `JOB_STEP` | Bậc | `JOB_GRADE` | Bậc 1, 2, 3 thuộc ngạch |
| `UNIT_TYPE` | Loại đơn vị | — | Phòng, Ban, Nhóm, Bộ phận… |

## Việc còn mở

| # | Việc | Ghi chú |
|---|------|---------|
| 1 | Refactor code: tách entity cũ → CAT, migration DB, đổi API, frontend | doc-debt #13 |
| 2 | OST features `ost-catalogs`, `ost-members` cần cập nhật UC/FR/AC theo DEC-REQ-009 | doc-debt #12 (phần OST) |

## Nguồn gốc

Tách từ module OST (Cơ cấu tổ chức): 4 danh mục nghề nghiệp (Chức danh, Chức vụ, Ngạch) + Loại đơn vị, bổ sung Bậc (JobStep) và mô hình 3 tầng scope + override. Quyết định [DEC-REQ-009](../../memory/decision-log.md) (2026-12-01).
