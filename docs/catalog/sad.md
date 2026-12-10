---
id: "CAT-CMP-001"
kind: CMP
module: CAT
version: 0.1.0
status: draft
traces:
  refines:
    - "CAT-BR-001"
    - "CAT-BR-004"
    - "CAT-BR-008"
    - "CAT-BR-019"
    - "CAT-BR-027"
---

# CAT-CMP-001 — Thiết kế module Catalog

> Quyết định kiến trúc chi tiết: [ADR 2026-12-04](../_shared/adr/2026-12-04_platform_catalog-module.md). Luật nghiệp vụ: features [cat-management](./cat-management/br.md), [cat-override](./cat-override/br.md), [cat-query](./cat-query/br.md), [cat-seed](./cat-seed/br.md).

## 1. Giới thiệu

Module Catalog (`Platform.Catalog`) quản lý danh mục dùng chung cho toàn hệ thống: nhóm (CatalogGroup) và mục (CatalogItem), phân cấp 3 tầng scope (System / Tenant / Org), hỗ trợ override (shadow), phân cấp cha-con (inter-group và intra-group).

Consumer module (OST, HR, Workflow…) gọi Catalog qua Contracts interface (in-process), nhận danh sách effective items với Id ổn định.

## 2. Mục tiêu & Ràng buộc

| # | Mục tiêu | Trace |
|---|----------|-------|
| G1 | Consumer gọi 1 method, nhận flat list với Id stable | CAT-BR-009, CAT-BR-028 |
| G2 | Cache-friendly — data ít đổi, query thường xuyên | CAT-BR-030 |
| G3 | Không circular dependency | ADR B4 |
| G4 | Lock check ở middleware, không ở CAT | CAT-BR-034 |
| G5 | Không backward-compatible — clean cut migration | ADR M3 |

## 3. ERD

### 3.1 Bảng `catalog_group`

```
catalog_group
──────────────────────────────────────────────────────────
id                  uuid        PK, gen_random_uuid()
code                varchar     NOT NULL
name                varchar     NOT NULL
tenant_id           uuid        NULL (NULL = System scope)
org_id              uuid        NULL (NULL = System/Tenant scope)
parent_group_code   varchar     NULL (inter-group, 1 cấp — CAT-BR-019)
sort_order          int         NOT NULL DEFAULT 0
is_system           boolean     NOT NULL DEFAULT false
metadata            jsonb       NULL
is_deleted          boolean     NOT NULL DEFAULT false
created_at          timestamptz NOT NULL
created_by          uuid        NULL
updated_at          timestamptz NULL
updated_by          uuid        NULL
──────────────────────────────────────────────────────────
UNIQUE: 3 partial indexes cho NULL handling:
  - (code) WHERE tenant_id IS NULL AND org_id IS NULL AND NOT is_deleted
  - (code, tenant_id) WHERE org_id IS NULL AND tenant_id IS NOT NULL AND NOT is_deleted
  - (code, tenant_id, org_id) WHERE org_id IS NOT NULL AND NOT is_deleted
```

### 3.2 Bảng `catalog_item`

```
catalog_item
──────────────────────────────────────────────────────────
id                          uuid        PK, gen_random_uuid()
group_code                  varchar     NOT NULL
code                        varchar     NOT NULL
name                        varchar     NOT NULL
tenant_id                   uuid        NULL
org_id                      uuid        NULL
parent_item_id              uuid        NULL (inter-group: item ở group cha — CAT-BR-019)
parent_in_group_item_id     uuid        NULL (intra-group: item cha cùng group — CAT-BR-020)
sort_order                  int         NOT NULL DEFAULT 0
is_active                   boolean     NOT NULL DEFAULT true
is_hidden                   boolean     NOT NULL DEFAULT false
is_system                   boolean     NOT NULL DEFAULT false
metadata                    jsonb       NULL
is_deleted                  boolean     NOT NULL DEFAULT false
created_at                  timestamptz NOT NULL
created_by                  uuid        NULL
updated_at                  timestamptz NULL
updated_by                  uuid        NULL
──────────────────────────────────────────────────────────
UNIQUE: 3 partial indexes (giống group):
  - (group_code, code) WHERE tenant_id IS NULL AND org_id IS NULL AND NOT is_deleted
  - (group_code, code, tenant_id) WHERE org_id IS NULL AND tenant_id IS NOT NULL AND NOT is_deleted
  - (group_code, code, tenant_id, org_id) WHERE org_id IS NOT NULL AND NOT is_deleted

INDEX:
  - (group_code, tenant_id, org_id) — scope query
  - (parent_item_id) — inter-group lookup
  - (parent_in_group_item_id) — intra-group lookup
```

### 3.3 Satellite tables (consumer-owned)

Pattern: `{module}_{group}_ext`

```
Ví dụ: ost_unit_type_ext (module OST sở hữu)
──────────────────────────────────────────────────────────
catalog_item_id     uuid        PK (trỏ catalog_item.id, không FK vật lý)
icon                varchar     NOT NULL DEFAULT 'circle'
color               varchar     NULL
──────────────────────────────────────────────────────────
```

Consumer tự tạo migration cho satellite table. CAT không biết về satellite.

### 3.4 ERD Diagram

```
┌──────────────────┐         ┌──────────────────┐
│  catalog_group   │ 1───N   │  catalog_item    │
│──────────────────│ (by     │──────────────────│
│ id          PK   │ group_  │ id          PK   │
│ code             │ code)   │ group_code       │
│ name             │         │ code             │
│ tenant_id        │         │ name             │
│ org_id           │         │ tenant_id        │
│ parent_group_code│         │ org_id           │
│ sort_order       │         │ parent_item_id   │──→ catalog_item.id (inter-group)
│ is_system        │         │ parent_in_group_ │──→ catalog_item.id (intra-group)
│ metadata         │         │   item_id        │
│ is_deleted       │         │ sort_order       │
└──────────────────┘         │ is_active        │
                             │ is_hidden        │
                             │ is_system        │
                             │ metadata         │
                             │ is_deleted       │
                             └────────┬─────────┘
                                      │ id (không FK)
                             ┌────────┴─────────┐
                             │ ost_unit_type_ext │  ← consumer-owned satellite
                             │──────────────────│
                             │ catalog_item_id   │
                             │ icon              │
                             │ color             │
                             └──────────────────┘
```

## 4. API Design

### 4.1 Endpoints

| Method | Path | Mô tả | Trace |
|--------|------|-------|-------|
| GET | `/api/v1/catalogs` | Danh sách groups (effective) | CAT-BR-007 |
| POST | `/api/v1/catalogs` | Tạo group mới | CAT-BR-005 |
| PUT | `/api/v1/catalogs/{groupCode}` | Sửa group (hoặc tạo override group) | CAT-BR-008 |
| GET | `/api/v1/catalogs/{groupCode}/items` | Danh sách items effective | CAT-BR-007, CAT-BR-009 |
| POST | `/api/v1/catalogs/{groupCode}/items` | Tạo item mới hoặc override | CAT-BR-008 |
| PUT | `/api/v1/catalogs/{groupCode}/items/{code}` | Sửa item (hoặc sửa override) | CAT-BR-008 |
| DELETE | `/api/v1/catalogs/{groupCode}/items/{code}` | Xoá item/override (nếu chưa reference) | CAT-BR-013 |

### 4.2 Scope resolution

- `TenantId` và `OrgId` lấy từ **token + header** (cơ chế hiện tại: `MultiOrgMiddleware` → `IRequestScopeResolver`)
- Request body **không chứa scope** — scope implicit từ phiên đăng nhập
- Platform admin (realm=platform): scope = System (tenantId=null, orgId=null)
- Tenant admin: scope = Tenant
- Org admin: scope = Org

### 4.3 Response format — Effective Item

```json
{
  "id": "a02-system-guid",
  "code": "GD",
  "name": "Giám đốc điều hành",
  "groupCode": "JOB_POSITION",
  "parentItemId": null,
  "parentInGroupItemId": "a01-tgd-guid",
  "sortOrder": 2,
  "isActive": true,
  "isSystem": true,
  "metadata": { "level": 2 }
}
```

- `id` = Id bản gốc (System/Tenant) — stable
- `name`, `sortOrder`, `metadata` = tầng gần nhất (override nếu có)
- Items bị `isHidden=true` **không có** trong response
- Items `isActive=false` có trong response (đánh dấu) — consumer quyết hiển thị hay không

## 5. Merge Logic (Scope Resolution)

### 5.1 Algorithm `ListEffectiveItems`

```
Input: groupCode, tenantId, orgId
Output: List<EffectiveItem>

Bước 1 — Lấy tất cả items:
  SELECT * FROM catalog_item
  WHERE group_code = :groupCode
    AND is_deleted = false
    AND (
      (tenant_id IS NULL AND org_id IS NULL)                    -- System
      OR (tenant_id = :tenantId AND org_id IS NULL)             -- Tenant
      OR (tenant_id = :tenantId AND org_id = :orgId)            -- Org
    )

Bước 2 — Group by Code, tầng gần nhất thắng:
  Priority: Org (3) > Tenant (2) > System (1)
  Với mỗi code: giữ item có priority cao nhất → gọi là "winner"

Bước 3 — Xác định effective Id:
  Nếu winner là override (cùng code tồn tại ở scope cao hơn):
    effectiveId = Id của item scope cao nhất (System > Tenant)
  Nếu winner là item gốc (không có bản gốc scope cao hơn):
    effectiveId = Id của chính nó

Bước 4 — Resolve parent:
  Với mỗi effective item:
    a. parentItemId (inter-group):
       - Winner có parentItemId → dùng
       - Winner không có (null) VÀ có bản gốc → lấy từ bản gốc
    b. parentInGroupItemId (intra-group):
       - Winner có parentInGroupItemId → dùng
       - Winner không có (null) VÀ có bản gốc → lấy từ bản gốc
       - Resolve parent Id → tìm effective item cùng group có Id đó → trả effectiveId

Bước 5 — Filter:
  - Loại items có isHidden = true (từ winner)
  - Giữ items isActive = false (trả kèm flag)
  - Validate: cấm ẩn item có con trong effective tree (CAT-BR-015)
```

### 5.2 Ví dụ merge

```
DB:
  A01  TGD  System  parent=null           Name="TGĐ"
  A02  GD   System  parent=A01            Name="Giám đốc"
  A04  TP   System  parent=A02            Name="Trưởng phòng"
  B01  GD   OrgX    parent=null           Name="Giám đốc ĐH"

Merge cho OrgX:
  Code=TGD → chỉ System A01 → effective: {id:A01, name:"TGĐ", parent:null}
  Code=GD  → System A02 + OrgX B01 → OrgX thắng
             effectiveId = A02 (System gốc)
             B01 có parent=null → dùng (override lưu parent)
             → effective: {id:A02, name:"Giám đốc ĐH", parent:null}
  Code=TP  → chỉ System A04 → parent=A02
             → effective: {id:A04, name:"Trưởng phòng", parent:A02}
```

## 6. Contracts (Consumer Interface)

### 6.1 Package structure

```
Platform.Catalog.Contracts    ← interfaces + models, consumer reference
Platform.Catalog              ← domain logic, merge, validation
Platform.Catalog.EntityFramework  ← EF persistence, migration
Platform.Catalog.Api          ← HTTP controllers
```

### 6.2 ICatalogReader

```csharp
namespace Platform.Catalog.Contracts;

public interface ICatalogReader
{
    /// <summary>Danh sách effective items cho scope hiện tại.</summary>
    Task<IReadOnlyList<EffectiveCatalogItem>> ListEffectiveItemsAsync(
        string groupCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);

    /// <summary>Một effective item theo code.</summary>
    Task<EffectiveCatalogItem?> GetEffectiveItemAsync(
        string groupCode,
        string itemCode,
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);

    /// <summary>Danh sách effective groups cho scope hiện tại.</summary>
    Task<IReadOnlyList<EffectiveCatalogGroup>> ListEffectiveGroupsAsync(
        Guid? tenantId,
        Guid? orgId,
        CancellationToken cancellationToken = default);
}

public sealed record EffectiveCatalogItem(
    Guid Id,
    string GroupCode,
    string Code,
    string Name,
    Guid? ParentItemId,
    Guid? ParentInGroupItemId,
    int SortOrder,
    bool IsActive,
    bool IsSystem,
    string? MetadataJson);

public sealed record EffectiveCatalogGroup(
    Guid Id,
    string Code,
    string Name,
    string? ParentGroupCode,
    int SortOrder,
    bool IsSystem,
    string? MetadataJson);
```

### 6.3 ICatalogUsageChecker

```csharp
/// <summary>
/// Consumer đăng ký callback kiểm tra trước khi vô hiệu/ẩn/xoá item (CAT-BR-029).
/// DI: AddScoped, nhiều implementation → CAT gọi tất cả.
/// </summary>
public interface ICatalogUsageChecker
{
    /// <summary>Trả true nếu consumer đang sử dụng item này.</summary>
    Task<bool> IsInUseAsync(Guid catalogItemId, CancellationToken cancellationToken = default);
}
```

### 6.4 ICatalogWriter (internal — chỉ CAT API dùng)

```csharp
public interface ICatalogWriter
{
    Task<CatalogItem> CreateItemAsync(CreateCatalogItemInput input, CancellationToken ct);
    Task<CatalogItem> UpdateItemAsync(UpdateCatalogItemInput input, CancellationToken ct);
    Task DeleteItemAsync(string groupCode, string itemCode, Guid? tenantId, Guid? orgId, CancellationToken ct);
    Task<CatalogGroup> CreateGroupAsync(CreateCatalogGroupInput input, CancellationToken ct);
    Task<CatalogGroup> UpdateGroupAsync(UpdateCatalogGroupInput input, CancellationToken ct);
}
```

## 7. Cache Strategy

| Aspect | Giải pháp | Trace |
|--------|----------|-------|
| Cache key | `catalog:{groupCode}:{tenantId}:{orgId}` | — |
| Cache level | Per-org effective list (đã merge) | P1 |
| TTL | 1 giờ (cấu hình qua Setting) | P2 |
| Invalidation | Khi admin CRUD item/group → clear cache keys liên quan (cùng group, cùng org + tất cả org cùng tenant nếu sửa scope Tenant, tất cả nếu sửa scope System) | P1 |
| Technology | `Platform.Caching` (memory + Redis distributed) | Đã có |
| Pub/sub | `IMemoryCacheInvalidationPublisher` (Redis) → invalidate memory cache trên các instance | Đã có |

## 8. Migration Plan

### 8.1 Clean cut (ADR M3)

```
Migration 1: Tạo schema mới
  - CREATE TABLE catalog_group (...)
  - CREATE TABLE catalog_item (...)
  - CREATE partial unique indexes
  - INSERT INTO catalog_group (seed System groups: JOB_TITLE, JOB_POSITION, JOB_GRADE, JOB_STEP, UNIT_TYPE)
  - INSERT INTO catalog_item (seed System items cho mỗi group)

Migration 2: Xoá schema cũ
  - DROP TABLE org_structure_job_title (nếu có)
  - DROP TABLE org_structure_job_grade (nếu có)
  - DROP TABLE org_structure_job_position (nếu có)
  - DROP TABLE org_structure_unit_type (nếu có)
  - ALTER TABLE org_structure_unit: DROP COLUMN unit_type, ADD COLUMN unit_type_catalog_item_id uuid
```

### 8.2 Code refactor

| Xoá | Thay bằng |
|-----|----------|
| `IJobTitleEntity`, `IOrgNamedCatalogEntity`, `IOrgUnitTypeEntity`, `IPositionEntity` | `ICatalogReader` từ `Platform.Catalog.Contracts` |
| `OrgNamedCatalogService`, `JobTitleCatalogService`, `JobGradeService`, `JobPositionService`, `OrgUnitTypeService` | `CatalogService` (internal CAT) |
| `OrgStructureCatalogOptions` (seed on first access) | EF migration `InsertData` |
| `OrgStructureCatalogExtensions.AddOrgStructureCatalogs<...>()` | `AddCatalog()` + `AddCatalogEntityFramework()` |
| `/api/v1/org-structure/unit-types`, `/job-positions`, `/job-grades`, `/job-titles` | `/api/v1/catalogs/{groupCode}/items` |

## 9. Dependency Graph

```
        ┌─────────────────────────┐
        │  IAM (auth/RBAC)        │
        └────────▲────────▲───────┘
                 │        │
        ┌────────┴───┐    │
        │  ORG       │    │
        └────────▲───┘    │
                 │        │
        ┌────────┴────────┴───────┐
        │  CAT (Catalog)          │
        │  Platform.Catalog       │
        │  .Contracts             │
        │  .EntityFramework       │
        │  .Api                   │
        └────▲──────────▲────────┘
             │          │
   ┌─────────┴──┐  ┌───┴──────────┐
   │  OST       │  │  SET         │
   │  (consumer)│  │  (metadata   │
   │            │  │   schema)    │
   └────────────┘  └──────────────┘
```

Hướng dependency luôn đi lên — không có cycle (ADR B4).

## 10. Mối quan tâm xuyên suốt

| Concern | Giải pháp | Trace |
|---------|----------|-------|
| Lock (tenant/org bị khoá) | Middleware `MultiOrgMiddleware` → `ReadOnlyRequestFilter` chặn write. CAT không kiểm. | CAT-BR-034, ADR B3 |
| Authorization | RBAC qua IAM. Controller dùng `[Authorize]` + kiểm role (ADMIN/TENANT_ADMIN/ORG_ADMIN) theo scope. | CAT-BR-004 |
| Audit | `created_at/by`, `updated_at/by` trên mỗi row. Dùng `ILogCreatedEntity`, `ILogUpdatedEntity`. | Convention .NET |
| Soft-delete | `is_deleted` flag. Unique index lọc `NOT is_deleted`. | CAT-BR-013 |
| Multitenancy | `tenant_id` trên mỗi row. Scope từ `ICurrentTenant` / `ICurrentOrg`. | CAT-BR-004 |

## 11. Rủi ro & Nợ kỹ thuật

| # | Rủi ro / Nợ | Mức | Giải pháp |
|---|------------|-----|----------|
| R1 | Cache invalidation phức tạp khi sửa System scope (ảnh hưởng mọi Org) | Trung bình | Pub/sub Redis invalidation, chấp nhận stale ngắn |
| R2 | Merge logic phức tạp — cần test kỹ | Trung bình | Unit test cho mọi case: override, hierarchy, effective Id |
| R3 | doc-debt #12: TC cho CAT chưa viết | Trung bình | Viết trước khi code |
| R4 | doc-debt #13: Refactor code OST → CAT | Cao | Migration plan §8 |
| R5 | Satellite table pattern chưa có convention chung | Thấp | Tài liệu hoá trong dev-guide |
