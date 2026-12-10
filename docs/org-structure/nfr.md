---
id: OST-NFR-001
kind: NFR
module: OST
version: "—"
status: Draft
traces:
  refines:
    - OST-FR-001
    - OST-FR-003
    - OST-FR-009
    - OST-FR-011
---

# Yêu cầu phi chức năng — Module Cơ cấu tổ chức (OrgStructure)

## Hiệu năng

| # | Yêu cầu | Đo bằng | Ngưỡng | Trace |
|---|---------|---------|--------|-------|
| NFR-P1 | Danh sách đơn vị (toàn Org) trả về trong thời gian chấp nhận được | Response time API `GET /units` | ≤ 500 ms với ≤ 500 đơn vị | OST-FR-011 |
| NFR-P2 | Truy vấn cây con (`GetDescendants`) không chậm hơn tuyến tính theo số node | Response time API `GET /units/{id}/descendants` | ≤ 300 ms với cây ≤ 200 node | OST-FR-011 |
| NFR-P3 | Di chuyển đơn vị ghi lại path nhánh con trong một transaction | Response time API `PATCH /units/{id}/parent` | ≤ 1 s với nhánh ≤ 100 node | OST-FR-003 |

## Khả năng mở rộng

| # | Yêu cầu | Ghi chú |
|---|---------|---------|
| NFR-S1 | Hỗ trợ ≥ 500 đơn vị / Org mà không cần thay đổi kiến trúc | Materialized path, index `IX(Path)` |
| NFR-S2 | Danh mục (loại đơn vị, chức vụ, ngạch, chức danh) mở rộng do host, không hard-code trong module | Catalog seed-on-first-access, `OrgStructureCatalogOptions` |

## Bảo mật

| # | Yêu cầu | Trace |
|---|---------|-------|
| NFR-SEC1 | Mọi endpoint yêu cầu authenticated + Working Scope (`TenantId` + `OrgId`) | Tất cả FR |
| NFR-SEC2 | Dữ liệu Org A không truy cập được từ Org B — scope bắt buộc trên mọi truy vấn | OST-BR-001 |
| NFR-SEC3 | ABAC filter theo đơn vị: hỗ trợ policy `WithinOuSubtree` qua `OrgUnitPathFilter` | OST-FR-011 |

## Khả năng bảo trì

| # | Yêu cầu |
|---|---------|
| NFR-M1 | Entity interface trong module; class concrete + migration do host sở hữu — module không chứa migration |
| NFR-M2 | Facade `IOrgStructureManager` là điểm vào duy nhất cho logic nghiệp vụ cây — không gọi store trực tiếp từ controller |
| NFR-M3 | Unit test cover logic nghiệp vụ chính: tạo, di chuyển (cycle), vô hiệu (guard), template (preview/apply), descendants |

## Khả năng tương thích

| # | Yêu cầu |
|---|---------|
| NFR-C1 | `DepartmentId` deprecated — alias tạm, dùng `OrganizationalUnitId` + `UnitType` làm tên chuẩn |
| NFR-C2 | `IOrganizationalUnitScope` trong Abstractions — module khác reference nhẹ, không kéo toàn bộ OrgStructure |

## Khả năng quan sát

| # | Yêu cầu |
|---|---------|
| NFR-O1 | Lỗi nghiệp vụ trả error code qua `OrgStructureErrorCode` — client phân biệt được loại lỗi (code trùng, cycle, cha vô hiệu, working scope thiếu) |
