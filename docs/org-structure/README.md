# OST — Cơ cấu tổ chức (Org Structure)

Module quản lý cơ cấu tổ chức: đơn vị (phòng ban xếp thành cây) và thành viên. Danh mục nghề nghiệp (chức danh, chức vụ, ngạch, bậc) và loại đơn vị tham chiếu từ module **CAT** (Danh mục dùng chung). Hồ sơ doanh nghiệp (pháp nhân) gắn vào đơn vị tham chiếu từ module **BPF** (Business Profile).

| Status | Owner |
|--------|-------|
| Draft  | BA    |

## Features

| Folder | Tên | FR | UC | AC |
|--------|-----|----|----|-----|
| [ost-unit-crud](ost-unit-crud/) | Quản lý đơn vị tổ chức | FR-001, FR-002, FR-003 | UC-001, UC-002, UC-003 | AC-001…009 |
| [ost-unit-lifecycle](ost-unit-lifecycle/) | Vô hiệu hoá / kích hoạt đơn vị | FR-004 | UC-004 | AC-010…014 |
| ~~[ost-legal-entity](ost-legal-entity/)~~ | ~~Quản lý pháp nhân~~ → gom vào BPF | — | — | — |
| [ost-catalogs](ost-catalogs/) | Satellite loại đơn vị (icon, màu) — danh mục → CAT | FR-006 | UC-006 | AC-021…023 |
| ~~[ost-positions](ost-positions/)~~ | ~~Quản lý vị trí trên sơ đồ~~ | — | — | — |
| [ost-members](ost-members/) | Gán thành viên vào đơn vị | FR-009 | UC-009 | AC-030…032 |
| [ost-template](ost-template/) | Áp mẫu cơ cấu | FR-010 | UC-010 | AC-033…034 |
| [ost-viewer](ost-viewer/) | Xem cây cơ cấu và thành viên | FR-011 | UC-011 | AC-035…036 |

> **ost-positions** bỏ theo DEC-REQ-009 (2026-12-01). Reporting line dùng cây chức vụ cha-con (CatalogItem `JOB_POSITION`) + cây phòng ban.
>
> **ost-legal-entity** gom vào module BPF theo DEC-REQ-010 bổ sung (2026-12-02). Pháp nhân = hồ sơ doanh nghiệp (BPF) có MST gắn vào đơn vị.

## Mô hình nghiệp vụ

- Cơ cấu tổ chức thuộc về **một** tổ chức (Org). Mỗi Org có cơ cấu riêng.
- Cơ cấu gồm: **đơn vị** (phòng ban xếp thành cây) và **thành viên** (người dùng được gán vào đơn vị).
- Đơn vị có thể gắn **hồ sơ doanh nghiệp** (Business Profile, module BPF) — đây chính là pháp nhân (N:1, nhiều đơn vị gắn cùng 1 hồ sơ).
- Danh mục tham chiếu từ module **CAT**: **loại đơn vị** (`UNIT_TYPE`), **chức danh** (`JOB_TITLE`), **chức vụ** (`JOB_POSITION`), **ngạch** (`JOB_GRADE`), **bậc** (`JOB_STEP`).
- Reporting line = **cây chức vụ cha-con** (CatalogItem `JOB_POSITION`) × **cây phòng ban** (OrgUnit parent).

## Việc còn mở

| # | Việc | Ghi chú |
|---|------|---------|
| 1 | ~~Thuật ngữ chưa có trong glossary~~ | ✅ Đã bổ sung — DEC-REQ-009 |
| 2 | ~~Danh mục chức vụ / ngạch thuộc module nào~~ | ✅ Module CAT — DEC-REQ-009 |
| 3 | Code site Platform cho OST chưa có | doc-debt #4 |
| 4 | ~~Luật xoá loại đơn vị khi đang có đơn vị gắn~~ | Chuyển sang `CAT-BR-009` |
| 5 | ~~FR/UC/AC của ost-catalogs, ost-members cần cập nhật theo DEC-REQ-009~~ | ✅ ost-catalogs sửa xong (satellite only, chức danh deprecated → CAT). ost-members BR-016 đã trỏ CAT |
| 6 | Refactor code: entity, API, migration theo module CAT và BPF | doc-debt #13 |
| 7 | ~~Legal Entity entity riêng~~ | ✅ Gom vào BPF — DEC-REQ-010 |

## Nguồn gốc

Tách từ `docs/03-modules/org-structure/` (DOC-04…07) sang cấu trúc feature-based. DEC-REQ-009 (2026-12-01): tách danh mục ra CAT, bỏ OrgChartPosition. DEC-REQ-010 bổ sung (2026-12-02): gom Legal Entity vào BPF.
