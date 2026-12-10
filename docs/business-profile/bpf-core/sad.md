---
kind: SAD
module: BPF
feature: bpf-core
status: Draft
---

# SAD — bpf-core (Business Profile)

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-12-02 | SA | Draft |

## 1. Context

Module Business Profile (BPF) quản lý hồ sơ doanh nghiệp — MST, địa chỉ, ngân hàng, người đại diện pháp luật — dùng trên hoá đơn, hợp đồng, báo cáo pháp lý.

- Org/Tenant: mỗi entity có 1 hồ sơ (1:1, upsert).
- OrgUnit: mỗi đơn vị gắn tối đa 1 hồ sơ (1:1); đơn vị không gắn riêng → thừa kế từ đơn vị cha trên cây. Hồ sơ gắn vào OrgUnit = pháp nhân.
- Code hiện có: `Platform.Modules.OrgProfile` (3 project, composite key OwnerType/OwnerId, 17 trường, chưa có MST).
- Quyết định: DEC-REQ-009, DEC-REQ-010.
- FR: `BPF-FR-001` (xem), `BPF-FR-002` (cập nhật), `BPF-FR-003` (tạo pháp nhân).

## 2. Data Model (ERD)

### 2.1. Bảng `business_profile`

Thay thế `org_profile` (cũ) + `legal_entity` (gom).

```sql
CREATE TABLE business_profile (
    -- PK + scope (IEntity<Guid>, ITenantEntity)
    id                   UUID        PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id            UUID        NOT NULL,   -- ITenantEntity → EF query filter
    org_id               UUID        NULL,       -- scope Org; NULL cho Tenant profile

    -- Lookup chủ sở hữu 1:1
    owner_type           VARCHAR(20) NULL,       -- 'Org' | 'Tenant' | NULL (pháp nhân standalone)
    owner_id             UUID        NULL,       -- OrgId hoặc TenantId khi owner_type set

    -- 18 trường lõi
    tax_code             VARCHAR(20) NOT NULL,   -- MST — bắt buộc (BPF-BR-001)
    address              VARCHAR(1000),
    province             VARCHAR(400),
    phone                VARCHAR(30),
    fax                  VARCHAR(30),
    email                VARCHAR(320),
    website              VARCHAR(1000),
    logo_url             VARCHAR(1000),
    payment_code         VARCHAR(50),
    representative       VARCHAR(400),
    representative_title VARCHAR(400),
    legal_rep_phone      VARCHAR(30),
    legal_rep_dob        DATE,
    legal_rep_gender     INT,
    legal_rep_passport   VARCHAR(50),
    identity_card        VARCHAR(50),
    use_identity_card    BOOLEAN     DEFAULT FALSE,
    bank_account         VARCHAR(50),
    bank_name            VARCHAR(400),

    -- Audit (ILogCreatedEntity, ILogUpdatedEntity)
    created_at           TIMESTAMP   NOT NULL,   -- DateTime UTC
    created_by           UUID        NOT NULL,
    updated_at           TIMESTAMP   NOT NULL,
    updated_by           UUID        NOT NULL,

    -- Constraints
    CONSTRAINT uq_bpf_org_tax   UNIQUE (tenant_id, org_id, tax_code),  -- BPF-BR-006
    CONSTRAINT uq_bpf_owner     UNIQUE (owner_type, owner_id)          -- 1:1 Org/Tenant
);

CREATE INDEX ix_bpf_tenant_org ON business_profile (tenant_id, org_id);
```

### 2.2. Sửa bảng `org_unit`

```sql
ALTER TABLE org_unit
    ADD COLUMN business_profile_id UUID NULL
        REFERENCES business_profile(id),
    DROP COLUMN legal_entity_id;
```

### 2.3. Bỏ bảng

```sql
DROP TABLE legal_entity;          -- gom vào business_profile (DEC-REQ-010)
DROP TABLE legal_entity_profile;  -- nếu có bảng riêng DetailsJson
DROP TABLE org_chart_position;    -- DEC-REQ-009
```

### 2.4. Entity C# (convention)

```
BusinessProfileEntity : IEntity<Guid>, ITenantEntity, ILogCreatedEntity, ILogUpdatedEntity
├── Id            : Guid        (PK)
├── TenantId      : Guid        (ITenantEntity → EF query filter)
├── OrgId         : Guid?       (nullable — Tenant profile không có Org)
├── OwnerType     : string?     ('Org' | 'Tenant' | null)
├── OwnerId       : Guid?
├── TaxCode       : string      (required, max 20)
├── Address…BankName : string?  (17 trường tuỳ chọn)
├── CreatedAt     : DateTime    (UTC, ILogCreatedEntity)
├── CreatedBy     : Guid        (ILogCreatedEntity)
├── UpdatedAt     : DateTime    (UTC, ILogUpdatedEntity)
└── UpdatedBy     : Guid        (ILogUpdatedEntity)
```

### 2.5. Quan hệ

```
Org ──1:1──► business_profile (owner_type='Org', owner_id=OrgId)
Tenant ──1:1──► business_profile (owner_type='Tenant', owner_id=TenantId)
org_unit ──1:0..1──► business_profile (FK business_profile_id, nullable)
   └── không gắn → thừa kế từ org_unit cha gần nhất trên path
```

### 2.6. Thừa kế hồ sơ trên cây phòng ban

[Kỹ thuật] Resolve ở query time: đi ngược `org_unit.path` tìm nút cha gần nhất có `business_profile_id IS NOT NULL`. Không lưu `effective_business_profile_id` — tránh duplicate data.

```
Org "Tập đoàn ABC" → hồ sơ chính (owner_type='Org')
├── Chi nhánh HN → gắn hồ sơ "Chi nhánh HN" (tax_code 0123456789-001)
│   ├── Phòng KD HN   (business_profile_id = NULL → thừa kế "Chi nhánh HN")
│   └── Kho HN        (business_profile_id = NULL → thừa kế "Chi nhánh HN")
└── Ban Giám đốc      (business_profile_id = NULL → thừa kế hồ sơ chính Org)
```

### 2.7. Migration plan

| Bước | Mô tả |
|---|---|
| 1 | Tạo bảng `business_profile` |
| 2 | Migrate data `org_profile` → `business_profile`: sinh `id`, copy `tenant_id` từ Org, gán `created_by`/`updated_by` = system |
| 3 | Migrate data `legal_entity` → `business_profile`: copy fields, map `DetailsJson` → 17 trường |
| 4 | Thêm `org_unit.business_profile_id`, populate từ `org_unit.legal_entity_id` cũ |
| 5 | Drop `org_unit.legal_entity_id`, drop `legal_entity`, drop `org_chart_position` |
| 6 | Drop `org_profile` |

## 3. API Specification

### 3.1. Quy ước chung

- Base path: `/api/v1/`
- Request/Response: JSON, camelCase
- Auth: Bearer JWT (realm App)
- Error format: `{ "code": "9xxxx", "error": { "message": "..." } }` — Platform `BaseResponse` wrapper
- BPF error code block: `987xx` (cần đăng ký — TBD)

### 3.2. Danh mục endpoint

| # | Method | Path | FR | Mô tả |
|---|---|---|---|---|
| 1 | `GET` | `/app/org-profile` | FR-001 | Xem hồ sơ Org đang đăng nhập |
| 2 | `PUT` | `/app/org-profile` | FR-002 | Cập nhật hồ sơ Org (upsert) |
| 3 | `GET` | `/app/tenant-profile` | FR-001 | Xem hồ sơ Tenant đang đăng nhập |
| 4 | `PUT` | `/app/tenant-profile` | FR-002 | Cập nhật hồ sơ Tenant (upsert) |
| 5 | `GET` | `/app/org-structure/business-profiles` | FR-001 | Danh sách pháp nhân trong Org |
| 6 | `POST` | `/app/org-structure/business-profiles` | FR-003 | Tạo pháp nhân mới |
| 7 | `GET` | `/app/org-structure/business-profiles/{id}` | FR-001 | Chi tiết 1 pháp nhân |
| 8 | `PUT` | `/app/org-structure/business-profiles/{id}` | FR-002 | Sửa pháp nhân |
| 9 | `PUT` | `/app/org-structure/units/{id}/business-profile` | FR-003 | Gắn hồ sơ vào đơn vị |
| 10 | `DELETE` | `/app/org-structure/units/{id}/business-profile` | FR-003 | Bỏ gắn hồ sơ khỏi đơn vị |
| 11 | `GET` | `/app/org-structure/units/{id}/effective-business-profile` | FR-001 | Hồ sơ hiệu lực (gắn hoặc thừa kế) |

### 3.3. Chi tiết endpoint

#### `GET /app/org-profile` — Xem hồ sơ Org

- **Auth:** Bearer (realm App, có org claim)
- **Response 200:**
```json
{
  "taxCode": "0123456789",
  "address": "123 Lê Lợi, Q1, TP.HCM",
  "province": "TP.HCM",
  "phone": "028-1234-5678",
  "email": "info@abc.vn",
  "representative": "Nguyễn Văn A",
  "representativeTitle": "Giám đốc",
  "bankAccount": "0012345678",
  "bankName": "Vietcombank"
}
```
- **Response 200 (chưa có hồ sơ):** `null` hoặc object trống — FE hiển thị trang rỗng

#### `PUT /app/org-profile` — Cập nhật hồ sơ Org (upsert)

- **Auth:** Bearer + quyền sửa hồ sơ
- **Request body:** Giống response — 18 trường camelCase. `taxCode` required.
- **Response 200:** Object đã lưu
- **Error 400:** `taxCode` trống → `{ "code": "987xx", "error": { "message": "MST bắt buộc" } }`
- **Error 400:** `taxCode` trùng → `{ "code": "987xx", "error": { "message": "MST đã tồn tại trong Org" } }`
- **Error 403:** Org khoá ghi → `{ "code": "99403", "error": { "message": "..." } }`
- **Error 403:** Không có quyền sửa

#### `POST /app/org-structure/business-profiles` — Tạo pháp nhân

- **Auth:** Bearer + quyền quản lý hồ sơ
- **Request body:** 18 trường camelCase. `taxCode` required.
- **Response 200:** Object đã tạo (kèm `id`)
- **Error 400:** `taxCode` trống, trùng
- **Error 403:** Không có quyền

#### `PUT /app/org-structure/units/{id}/business-profile` — Gắn hồ sơ vào đơn vị

- **Auth:** Bearer + quyền quản lý cơ cấu
- **Request body:** `{ "businessProfileId": "uuid" }`
- **Response 200:** OrgUnit đã cập nhật
- **Error 400:** Đơn vị không hoạt động, hồ sơ không cùng Org

#### `DELETE /app/org-structure/units/{id}/business-profile` — Bỏ gắn

- **Auth:** Bearer + quyền quản lý cơ cấu
- **Response 200:** OrgUnit đã cập nhật (businessProfileId = null)

#### `GET /app/org-structure/units/{id}/effective-business-profile` — Hồ sơ hiệu lực

- **Auth:** Bearer
- **Response 200:** Object hồ sơ + `{ "source": "direct" | "inherited", "sourceUnitId": "uuid" }`
- **Response 200 (không có):** `null` — không có hồ sơ trên toàn nhánh

## 4. Truy vết

| FR | API | AC |
|---|---|---|
| BPF-FR-001 | GET org-profile, GET tenant-profile, GET business-profiles, GET effective-business-profile | AC-001, AC-002, AC-009 |
| BPF-FR-002 | PUT org-profile, PUT tenant-profile, PUT business-profiles/{id} | AC-003, AC-004, AC-005, AC-006, AC-007, AC-010, AC-011 |
| BPF-FR-003 | POST business-profiles, PUT units/{id}/business-profile, DELETE units/{id}/business-profile | AC-008, AC-010, AC-011 |

## 5. Việc còn mở

| # | Việc | Ghi chú |
|---|---|---|
| 1 | Error code block `987xx` — đăng ký chính thức | Chờ SA confirm dải mã |
| 2 | NFR: response time, concurrent, giới hạn file size (logo) | Chưa viết — doc-debt |
| 3 | Extension JSON schema: validate hay chỉ lưu? | Hiện chỉ lưu (BPF-BR-001) |
| 4 | GET/PUT tenant-profile: wiring controller + route | doc-debt #14 |
