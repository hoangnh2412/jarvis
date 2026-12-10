---
id: OST-CMP-001
kind: CMP
module: OST
version: "—"
status: Draft
traces:
  refines:
    - OST-FR-001
    - OST-FR-002
    - OST-FR-003
    - OST-FR-004
    - OST-FR-006
    - OST-FR-007
    - OST-FR-009
    - OST-FR-010
    - OST-FR-011
---

# OST-CMP-001 — Thiết kế module Cơ cấu tổ chức (OrgStructure)

## 1. Giới thiệu

Tài liệu mô tả kiến trúc kỹ thuật module **OrgStructure** — quản lý cây phòng ban, pháp nhân, chức danh, vị trí và thành viên bên trong một Org. ADR gốc: [`2026-10-17_platform_orgstructure-module.md`](../_shared/adr/2026-10-17_platform_orgstructure-module.md) (Accepted 2026-10-25).

**Phạm vi:** Cây tổ chức bên trong một Org. Không bao gồm: Catalog Org, Tenant, Authorization engine, payroll, workflow duyệt.

## 2. Mục tiêu & Ràng buộc kiến trúc

| # | Mục tiêu |
|---|----------|
| G1 | Một module phục vụ cả doanh nghiệp nhỏ (cây phẳng) và tập đoàn (nhiều cấp, pháp nhân, chi nhánh) |
| G2 | Entity + migration do host sở hữu — module cung cấp interface, host tạo class concrete |
| G3 | Facade đơn — `IOrgStructureManager` cho mọi thao tác cây, pháp nhân, chức danh, vị trí |
| G4 | Truy vấn cây con nhanh bằng materialized path (cột `Path`) |

| # | Ràng buộc | Nguồn |
|---|-----------|-------|
| C1 | Mọi dữ liệu thuộc đúng một `OrgId` | ADR C1 |
| C2 | Phụ thuộc `Platform.Orgs.Abstractions` — không reference `Platform.Orgs` runtime | ADR C2 |
| C3 | Orgs không reference OrgStructure (hướng một chiều) | ADR C3 |
| C4 | Soft-delete (`IsActive`); hard delete chỉ khi không còn reference | ADR C7 |
| C5 | Di chuyển đơn vị: validate không cycle, cùng OrgId, cha mới hoạt động | ADR C8 |

## 3. Stakeholder & Mối quan tâm

| Stakeholder | Mối quan tâm |
|-------------|-------------|
| Quản trị Org | CRUD cây nhanh, áp mẫu, quản lý danh mục |
| Người dùng cuối | Xem cây, tìm người theo đơn vị |
| Host developer | Entity do host sở hữu, DI builder fluent, migration tách biệt |
| Module Authorization | Lấy `OrganizationalUnitId`, `UnitType`, `LegalEntityId` qua `IOrganizationalUnitScope` |

## 4. Các góc nhìn kiến trúc

### 4.1 Sơ đồ package

```
modules/orgstructure/
├── Platform.OrgStructure/                    ← Domain (business logic)
│   ├── Services/IOrgStructureManager.cs      ← Facade interface
│   ├── Services/OrgStructureManager.cs       ← Facade implementation
│   ├── Services/IOrgCatalogServices.cs       ← Catalog service interfaces
│   ├── Persistence/IOrgStructureStore.cs     ← Store abstraction
│   ├── Models/OrgStructureModels.cs          ← Input/Output DTOs
│   ├── Templates/{Simple,Corporation,Holding}Template.cs
│   ├── OrgUnitPathFilter.cs                  ← Subtree expression builder
│   └── Extensions/AddPlatformOrgStructure    ← DI registration
│
├── Platform.OrgStructure.EntityFramework/    ← Persistence (EF Core)
│   ├── Persistence/OrgStructureStore.cs      ← IOrgStructureStore impl
│   ├── Services/OrgUnitTypeService.cs        ← IOrgUnitTypeService impl
│   ├── Services/OrgNamedCatalogServices.cs   ← JobGrade, JobPosition, JobTitle catalog
│   ├── Services/OrgUnitMemberService.cs      ← IOrgUnitMemberService impl
│   ├── Services/LegalEntityProfileService.cs ← ILegalEntityProfileService impl
│   └── Extensions/OrgStructureModelBuilderExtensions.cs ← EF model config
│
├── Platform.OrgStructure.Api/               ← HTTP API
│   ├── Controllers/OrgStructureController.cs ← ~30 REST endpoints
│   └── Extensions/OrgStructureApiExtensions.cs
│
├── Platform.OrgStructure.Abstractions/      ← Shared contracts
│   └── IOrganizationalUnitScope.cs
│
└── frontend/src/                            ← React SPA
    ├── pages/OrgStructurePage.tsx            ← Trang chính cây đơn vị
    ├── services/orgStructure.ts             ← Service layer (~25 API functions)
    └── components/                          ← Dialog, form, table dùng chung
```

### 4.2 Component & Trách nhiệm

| Component | Trách nhiệm | Technology | Trace FR |
|-----------|-------------|------------|----------|
| `IOrgStructureManager` | Facade: CRUD unit, legal entity, job title, position; move, set active, template, descendants | C# interface + generic impl | OST-FR-001…004, 010, 011 |
| `IOrgStructureStore` | Persistence abstraction: find/list/add entity, save changes | C# interface, EF impl | OST-FR-001…004 |
| `IOrgUnitTypeService` | CRUD loại đơn vị, seed mặc định khi Org chưa có | C# interface, EF impl | OST-FR-006 |
| `IJobTitleCatalogService` | Danh mục chức danh, seed mặc định | C# interface, EF impl | OST-FR-007 |
| `IOrgUnitMemberService` | Gán/sửa/vô hiệu thành viên; đếm thành viên theo đơn vị; đồng bộ claim | C# interface, EF impl | OST-FR-009 |
| `OrgUnitPathFilter` | Biểu thức LINQ `Contains` / `InSubtree` cho truy vấn nhánh con | C# static, expression tree | OST-FR-011 |
| `SimpleCompanyTemplate` / `CorporationTemplate` / `HoldingGroupTemplate` | Tạo preview cây mẫu từ tên gốc | C# static | OST-FR-010 |
| `OrgStructureController` | REST API versioned `/api/v1/org-structure` | ASP.NET Core | Tất cả FR |
| `OrgStructurePage` | UI cây đơn vị: tìm kiếm, tạo/sửa/di chuyển, vô hiệu, áp mẫu, quản lý danh mục, thành viên | React + TanStack Query | OST-FR-011, FR-001…010 |

### 4.3 ERD — Entity chính

```
┌────────────────────────────────┐
│ OrganizationalUnit (IOrganizationalUnitEntity)
├────────────────────────────────┤
│ Id          : Guid (PK)       │
│ OrgId       : Guid            │◄─── scoped by Org
│ TenantId    : Guid            │
│ ParentId    : Guid?           │──┐  self-ref (tree)
│ Code        : string(64) UQ   │  │
│ Name        : string(256)     │  │
│ UnitType    : string(64)      │  │
│ SortOrder   : int             │  │
│ IsActive    : bool            │  │
│ LegalEntityId : Guid?         │──┼──► LegalEntity.Id
│ Path        : string(1024) IX │  │
└────────────────────────────────┘  │
         ▲ ParentId ────────────────┘
         │
┌────────────────────────────────┐
│ LegalEntity (ILegalEntityEntity)
├────────────────────────────────┤
│ Id      : Guid (PK)           │
│ OrgId   : Guid                │
│ Code    : string(64) UQ       │
│ Name    : string(256)         │
│ TaxId   : string(32)?         │
│ IsActive: bool                │
└────────────────────────────────┘

┌────────────────────────────────┐
│ JobTitle (IJobTitleEntity)      │
├────────────────────────────────┤
│ Id    : Guid (PK)              │
│ OrgId : Guid                   │
│ Code  : string(64) UQ          │
│ Name  : string(256)            │
└────────────────────────────────┘

┌────────────────────────────────┐
│ Position (IPositionEntity)      │
├────────────────────────────────┤
│ Id                    : Guid (PK)
│ OrgId                 : Guid
│ OrganizationalUnitId  : Guid   │──► OrganizationalUnit.Id
│ JobTitleId            : Guid?  │──► JobTitle.Id
│ ReportsToPositionId   : Guid?  │──┐ self-ref (reporting)
│ IsActive              : bool   │  │
└────────────────────────────────┘  │
         ▲ ReportsToPositionId ─────┘

┌────────────────────────────────┐
│ OrgUnitType (IOrgUnitTypeEntity)
├────────────────────────────────┤
│ Id       : Guid (PK)          │
│ OrgId    : Guid                │
│ Code     : string(64) UQ      │
│ Name     : string(256)        │
│ Icon     : string(64)         │
│ SortOrder: int                 │
└────────────────────────────────┘

┌────────────────────────────────┐
│ OrgUnitMember (IOrgUnitMemberEntity)
├────────────────────────────────┤
│ Id                    : Guid (PK)
│ OrganizationalUnitId  : Guid   │──► OrganizationalUnit.Id
│ UserId                : Guid   │
│ JobPositionId         : Guid   │──► JobPosition (named catalog)
│ JobGradeId            : Guid   │──► JobGrade (named catalog)
│ JobTitleId            : Guid?  │──► JobTitle.Id
│ IsActive              : bool   │
│ UQ(OrganizationalUnitId, UserId)
└────────────────────────────────┘

Catalog phụ (OrgNamedCatalogEntity): JobGrade, JobPosition
  — cùng schema: Id, OrgId, Code, Name, SortOrder; seed mặc định khi Org trống.

LegalEntityProfile (ILegalEntityProfileEntity):
  — JSON profile mở rộng gắn vào LegalEntity (address, representative, v.v.)
```

### 4.4 Index

| Bảng | Index | Mục đích |
|------|-------|----------|
| OrganizationalUnit | `UQ(OrgId, Code)` | Mã duy nhất trong Org |
| OrganizationalUnit | `IX(ParentId)` | Lấy con trực tiếp |
| OrganizationalUnit | `IX(Path)` | Truy vấn nhánh con bằng prefix |
| LegalEntity | `UQ(OrgId, Code)` | Mã pháp nhân duy nhất |
| JobTitle | `UQ(OrgId, Code)` | Mã chức danh duy nhất |
| Position | `IX(OrganizationalUnitId)` | Liệt kê vị trí theo đơn vị |
| Position | `IX(ReportsToPositionId)` | Cây báo cáo |
| OrgUnitType | `UQ(OrgId, Code)` | Mã loại duy nhất |
| OrgUnitMember | `UQ(OrganizationalUnitId, UserId)` | Mỗi user một bản ghi trên mỗi đơn vị |

### 4.5 API endpoints

Base: `api/v{version}/org-structure`

| Method | Path | Mô tả | Trace FR |
|--------|------|-------|----------|
| GET | `/units` | Danh sách đơn vị theo OrgId | OST-FR-011 |
| POST | `/units` | Tạo đơn vị | OST-FR-001 |
| PUT | `/units/{id}` | Sửa đơn vị | OST-FR-002 |
| PATCH | `/units/{id}/parent` | Di chuyển đơn vị | OST-FR-003 |
| PATCH | `/units/{id}/active` | Vô hiệu / kích hoạt | OST-FR-004 |
| GET | `/units/{id}` | Chi tiết đơn vị | OST-FR-011 |
| GET | `/units/{id}/descendants` | Cây con | OST-FR-011 |
| GET | `/legal-entities` | Danh sách pháp nhân | — |
| POST | `/legal-entities` | Tạo pháp nhân | — |
| PUT | `/legal-entities/{id}` | Sửa pháp nhân | — |
| GET | `/legal-entities/{id}` | Chi tiết pháp nhân (kèm profile) | — |
| PATCH | `/legal-entities/{id}/active` | Vô hiệu / kích hoạt pháp nhân | — |
| GET | `/unit-types` | Danh sách loại đơn vị | OST-FR-006 |
| POST | `/unit-types` | Tạo loại đơn vị | OST-FR-006 |
| PUT | `/unit-types/{id}` | Sửa loại đơn vị | OST-FR-006 |
| DELETE | `/unit-types/{id}` | Xoá loại đơn vị | OST-FR-006 |
| GET | `/job-titles` | Danh sách chức danh | OST-FR-007 |
| POST | `/job-titles` | Tạo chức danh | OST-FR-007 |
| PUT | `/job-titles/{id}` | Sửa chức danh | OST-FR-007 |
| GET | `/job-positions` | Danh sách chức vụ | — |
| GET | `/job-grades` | Danh sách ngạch | — |
| GET | `/positions` | Danh sách vị trí | — |
| POST | `/positions` | Tạo vị trí | — |
| PUT | `/positions/{id}` | Sửa vị trí | — |
| PATCH | `/positions/{id}/active` | Vô hiệu / kích hoạt vị trí | — |
| GET | `/unit-members/summary` | Đếm thành viên theo đơn vị | OST-FR-009 |
| GET | `/unit-members/{unitId}` | Danh sách thành viên đơn vị | OST-FR-009 |
| POST | `/unit-members/{unitId}` | Gán thành viên | OST-FR-009 |
| PUT | `/unit-members/{memberId}` | Sửa thành viên | OST-FR-009 |
| PATCH | `/unit-members/{memberId}/active` | Vô hiệu / kích hoạt thành viên | OST-FR-009 |
| GET | `/templates/{code}/preview` | Xem trước mẫu cơ cấu | OST-FR-010 |
| POST | `/templates/apply` | Áp mẫu (sau xác nhận) | OST-FR-010 |
| GET | `/abac-filter` | Lấy OrgUnit path filter scope hiện tại | — |

### 4.6 Dependency graph

```
Platform.Orgs.Abstractions ◄── Platform.OrgStructure (validate OrgId qua IOrgCatalog)
Platform.DDD.Domain        ◄── Platform.OrgStructure (IEntity, IRepository, IUnitOfWork, exceptions)
Platform.Authentication    ◄── Platform.OrgStructure.Api (AppApiControllerBase, realm)

Platform.OrgStructure      ◄── Platform.OrgStructure.EntityFramework (store + catalog impl)
Platform.OrgStructure      ◄── Platform.OrgStructure.Api (controller)
Platform.OrgStructure.Abstractions ◄── modules khác muốn đọc scope OU
```

### 4.7 DI registration (Host)

```csharp
// 1. Domain + Store
builder.AddPlatformOrgStructure<OrganizationalUnit, LegalEntity, JobTitle, Position>()
       .UseEntityFramework<..., MasterUnitOfWork>();

// 2. Catalog services (seed-on-first-access)
builder.AddOrgStructureCatalogs<UnitType, JobGrade, JobPosition, Member,
                                 OrganizationalUnit, JobTitle, LegalEntity>();

// 3. API controller + WorkingScope
services.AddOrgStructureApi();
```

## 5. Mối quan tâm xuyên suốt

### 5.1 Multi-tenancy

- `OrgStructureStore` resolve `TenantId` từ `ICurrentTenantAccessor` và gọi `SwitchDbContextAsync` trước mỗi thao tác — dữ liệu luôn nằm đúng tenant DB.
- Entity `OrganizationalUnit` giữ cột `TenantId` denormalized (từ Org) để hỗ trợ query trực tiếp khi cần.

### 5.2 Working Scope

- `OrgStructureWorkingScopeService` đọc `TenantId` + `OrgId` từ header HTTP (`X-Tenant-Id`, `X-Org-Id`) qua `ITenantManager` và `IOrgManager`.
- Mọi endpoint controller gọi `workingScope.RequireAsync()` trước khi thao tác — thiếu scope → `403 Forbidden`.

### 5.3 Materialized Path

- Cột `Path` trên `OrganizationalUnit`: `/ma-goc/ma-con/ma-chau` — NormalizeCode bỏ dấu, slug hoá.
- Tạo / sửa / di chuyển đơn vị đều ghi lại `Path` của nút và toàn bộ con cháu (`RewritePaths`).
- Truy vấn nhánh con: `OrgUnitPathFilter.InSubtree<T>(path, selectedPath)` sinh expression `path == selected || path.StartsWith(selected + "/")` — dùng cho ABAC filter và `GetDescendantsAsync`.

### 5.4 Catalog seed-on-first-access

- `OrgNamedCatalogService<T>.ListAsync`: lần đầu gọi với `orgId`, nếu chưa có dữ liệu → seed từ `OrgStructureCatalogOptions` (host cấu hình).
- Áp dụng cho: JobGrade, JobPosition, JobTitle, UnitType.
- Không tự seed khi tạo Org — chỉ seed khi người dùng mở danh mục lần đầu.

### 5.5 Template (preview → confirm → apply)

- `PreviewTemplate(code, rootName)` trả `OrgStructureTemplatePreview` — danh sách node sẽ tạo, **không ghi DB**.
- `ApplyTemplateAsync(input)` kiểm tra `ConfirmCode` khớp, Org chưa có đơn vị → ghi batch.
- 3 mẫu built-in: `simple-company`, `corporation`, `holding-group`.

### 5.6 Bảo mật

- Controller kế thừa `AppApiControllerBase` — yêu cầu authenticated, realm-scoped.
- ABAC filter: `RequestOrgUnitScopeService` đọc `OrgStructureOptions.AbacHeaderName` → trả scope path cho policy engine.
- Working scope bắt buộc `TenantId` + `OrgId` — thiếu → `403`.

## 6. Tóm tắt quyết định kiến trúc

| # | Quyết định | ADR / DEC |
|---|-----------|-----------|
| D1 | Module name `Platform.OrgStructure` | ADR D1 |
| D2 | Một facade `IOrgStructureManager` | ADR D3 |
| D3 | Entity interface + host-owned concrete | ADR D4, C5 |
| D4 | Materialized Path cho cây | ADR D12 |
| D5 | LegalEntity trong cùng module | ADR D6 |
| D6 | Bỏ `DepartmentId`, dùng `OrganizationalUnitId` + `UnitType` | ADR D11 |
| D7 | Cây mẫu có preview, không tự seed | ADR D9 |
| D8 | Catalog seed-on-first-access | Implementation decision |
| D9 | Dữ liệu trên App DB schema `system` | ADR-009 |

## 7. Rủi ro & Nợ kỹ thuật

| # | Rủi ro / Nợ | Mức | Mitigation |
|---|-------------|-----|-----------|
| R1 | Cây sâu (>10 cấp) → `RewritePaths` ghi lại nhiều row khi di chuyển | Thấp | Cột `Path` max 1024 char; thực tế cây hiếm >7 cấp |
| R2 | `ListUnitsAsync` load toàn bộ Org vào memory | Trung bình | Org nhỏ (<500 đơn vị) OK; Org lớn cần phân trang server-side (chưa có) |
| R3 | Chưa có unit test cho Create/Update unit, catalogs, members | Cao | Bổ sung trong kế hoạch test — xem `tc.md` |
| R4 | Chưa có autotest E2E | Cao | Bổ sung trong kế hoạch test |
| R5 | Position assignment → user claim chưa implement | Trung bình | ADR phase Later; doc-debt đã ghi |
| R6 | `DepartmentId` deprecated nhưng chưa xoá khỏi mọi nơi | Thấp | Alias tạm, sửa dần trong cùng lượt platform |

## 8. Phê duyệt

_(Người duyệt + thời gian duyệt ghi khi review)_
