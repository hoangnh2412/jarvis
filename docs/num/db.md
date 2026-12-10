---
id: "NUM-DB-001"
kind: DB
module: "NUM"
feature: "numbering"
version: "—"
status: Draft
traces:
  refines:
    - "NUM-CMP-001"
---

# NUM-DB-001 — Data Model · Numbering

> Mô hình dữ liệu module NUM. Quyết định thiết kế: [ADR numbering-module](../_shared/adr/2026-12-05_platform_numbering-module.md) D3–D7, D11–D13. Kiến trúc tổng thể: [SAD NUM-CMP-001](sad.md).

## 1. ERD

```
┌──────────────────────────────┐         ┌──────────────────────────────────┐
│      NumberingTemplate       │         │       NumberingSequence          │
│──────────────────────────────│         │──────────────────────────────────│
│ Id           GUID       PK  │◄── FK ──│ TemplateId   GUID          FK   │
│ TenantId     GUID       NN  │         │ TenantId     GUID          NN   │
│ OrgId        GUID       NN  │         │ OrgId        GUID          NN   │
│ Key          nvarchar   NN  │         │ PeriodKey    nvarchar(32)  NN   │
│ Format       nvarchar   NN  │         │ PartitionKey nvarchar(256) NN   │
│ ResetCycle   smallint   NN  │         │ Counter      bigint        NN   │
│ Step         int        NN  │         │ State        nvarchar(max) NN   │
│ HistoryEnabled bit      NN  │         │ LastGeneratedAt datetime2  NULL │
│ Description  nvarchar   NULL│         │──────────────────────────────────│
│ IsActive     bit        NN  │         │ UQ: (TemplateId, PeriodKey,      │
│ CreatedAt    datetime2  NN  │         │      PartitionKey)               │
│──────────────────────────────│         └──────────────────────────────────┘
│ UQ: (TenantId, OrgId, Key)  │
└──────────────────────────────┘
              │
              │ FK (TemplateId)
              ▼
┌──────────────────────────────────┐
│       NumberingHistory           │
│──────────────────────────────────│
│ Id             bigint  PK IDENT │
│ TemplateId     GUID         FK  │
│ TenantId       GUID         NN  │
│ OrgId          GUID         NN  │
│ PeriodKey      nvarchar(32) NN  │
│ PartitionKey   nvarchar(256)NN  │
│ Counter        bigint       NN  │
│ FormattedValue nvarchar(500)NN  │
│ GeneratedAt    datetime2    NN  │
│ ContextJson    nvarchar(max)NN  │
│ IsDeleted      bit          NN  │
│ DeletedAt      datetime2   NULL │
│──────────────────────────────────│
│ IX: (TemplateId, IsDeleted,      │
│      GeneratedAt DESC)           │
└──────────────────────────────────┘
```

**Quan hệ:**
- Template `1` ── `*` Sequence (mỗi bộ period + partition = 1 row)
- Template `1` ── `*` History (khi `HistoryEnabled = true`)
- Sequence không FK đến History — history là side-effect

## 2. Từ điển dữ liệu

### 2.1 NumberingTemplate

| Cột | Kiểu | Null | Default | Mô tả | Trace |
|-----|------|------|---------|-------|-------|
| `Id` | `uniqueidentifier` | NN | `NEWID()` | PK | — |
| `TenantId` | `uniqueidentifier` | NN | — | Khách thuê sở hữu | ADR D2 |
| `OrgId` | `uniqueidentifier` | NN | — | Tổ chức sở hữu. `Guid.Empty` = chuỗi cấp khách thuê (sentinel) | ADR D2, D5 |
| `Key` | `nvarchar(100)` | NN | — | Khoá định danh, duy nhất trong (TenantId, OrgId). VD: `INVOICE` | NUM-BR-002 |
| `Format` | `nvarchar(500)` | NN | — | Chuỗi format có placeholder. VD: `HD-{YYYY}-{SEQ:5}` | NUM-BR-003, D16 |
| `ResetCycle` | `smallint` | NN | `0` | Chu kỳ reset: 0 = None, 1 = Yearly, 2 = Quarterly, 3 = Monthly | ADR D7, NUM-BR-106 |
| `Step` | `int` | NN | `1` | Bước nhảy mỗi lần cấp số | NUM-BR-003 |
| `HistoryEnabled` | `bit` | NN | `0` | Bật ghi lịch sử | ADR D12, NUM-BR-201 |
| `Description` | `nvarchar(500)` | NULL | — | Mô tả cho admin | — |
| `IsActive` | `bit` | NN | `1` | `0` = vô hiệu hoá (soft delete) | NUM-BR-006 |
| `CreatedAt` | `datetime2` | NN | `GETUTCDATE()` | Thời điểm tạo (UTC) | — |

**Constraints:**
- PK: `Id`
- UQ: `(TenantId, OrgId, Key)` — 1 khoá duy nhất trong 1 tổ chức
- CHECK: `Step > 0`
- CHECK: `ResetCycle IN (0, 1, 2, 3)`

### 2.2 NumberingSequence

| Cột | Kiểu | Null | Default | Mô tả | Trace |
|-----|------|------|---------|-------|-------|
| `Id` | `uniqueidentifier` | NN | `NEWID()` | PK | — |
| `TemplateId` | `uniqueidentifier` | NN | — | FK → NumberingTemplate.Id | ADR D4 |
| `TenantId` | `uniqueidentifier` | NN | — | Denormalize từ template — dùng cho EF query filter | — |
| `OrgId` | `uniqueidentifier` | NN | — | Denormalize từ template | — |
| `PeriodKey` | `nvarchar(32)` | NN | `''` | Chu kỳ hiện tại. `''` = không reset. `'2026'` = yearly. `'2026-Q4'` = quarterly. `'2026-12'` = monthly | ADR D7 |
| `PartitionKey` | `nvarchar(256)` | NN | `''` | Chiều tách dãy (thường OrgUnit ID). `''` = dãy chung | ADR D6 |
| `Counter` | `bigint` | NN | `0` | Vị trí hiện tại. `Next()` trả `Counter + Step` | ADR D8 |
| `State` | `nvarchar(max)` | NN | `'{}'` | JSON — hook guard/state data. VD: `{"lastInvoiceDate":"2026-12-05"}` | ADR D11 |
| `LastGeneratedAt` | `datetime2` | NULL | — | Lần cấp số cuối (UTC). NULL = chưa cấp | — |

**Constraints:**
- PK: `Id`
- FK: `TemplateId` → `NumberingTemplate(Id)` ON DELETE CASCADE
- UQ: `(TemplateId, PeriodKey, PartitionKey)` — 1 chuỗi duy nhất cho mỗi bộ (template, period, partition)
- CHECK: `Counter >= 0`

**Vì sao có `TenantId` + `OrgId` trên Sequence (denormalize):**
- EF global query filter cần `TenantId` trực tiếp trên row — không join qua Template mỗi query
- Giá trị copy từ Template lúc tạo Sequence, không đổi sau đó

### 2.3 NumberingHistory

| Cột | Kiểu | Null | Default | Mô tả | Trace |
|-----|------|------|---------|-------|-------|
| `Id` | `bigint IDENTITY` | NN | auto | PK, tăng tự động | — |
| `TemplateId` | `uniqueidentifier` | NN | — | FK → NumberingTemplate.Id | — |
| `TenantId` | `uniqueidentifier` | NN | — | Denormalize — query filter | — |
| `OrgId` | `uniqueidentifier` | NN | — | Denormalize | — |
| `PeriodKey` | `nvarchar(32)` | NN | — | Copy từ Sequence lúc ghi | — |
| `PartitionKey` | `nvarchar(256)` | NN | — | Copy từ Sequence lúc ghi | — |
| `Counter` | `bigint` | NN | — | Số đã cấp | — |
| `FormattedValue` | `nvarchar(500)` | NN | — | Chuỗi đã format. VD: `HD-2026-00042` | NUM-BR-202 |
| `GeneratedAt` | `datetime2` | NN | `GETUTCDATE()` | Thời điểm cấp (UTC) | — |
| `ContextJson` | `nvarchar(max)` | NN | `'{}'` | Toàn bộ context caller truyền. VD: `{"invoiceId":"X","createdBy":"user-A"}` | ADR D13, NUM-BR-202 |
| `IsDeleted` | `bit` | NN | `0` | Soft delete flag | ADR D12, NUM-BR-204 |
| `DeletedAt` | `datetime2` | NULL | — | Thời điểm xoá mềm (UTC) | — |

**Constraints:**
- PK: `Id` (bigint IDENTITY — append-only, tốc độ cao)
- FK: `TemplateId` → `NumberingTemplate(Id)` ON DELETE CASCADE
- Không có UNIQUE trên Counter — cùng template có thể có nhiều history row (khác period/partition)

## 3. Index

| Bảng | Index | Cột | Loại | Mục đích |
|------|-------|-----|------|----------|
| Template | `UQ_Template_TenantOrgKey` | `(TenantId, OrgId, Key)` | Unique | Khoá duy nhất trong Org |
| Template | `IX_Template_TenantId` | `(TenantId)` | Non-unique | EF query filter |
| Sequence | `UQ_Sequence_Identity` | `(TemplateId, PeriodKey, PartitionKey)` | Unique | MERGE ON clause — **bắt buộc** cho row-level lock (ADR D9) |
| Sequence | `IX_Sequence_TenantId` | `(TenantId)` | Non-unique | EF query filter |
| History | `IX_History_TemplateActive` | `(TemplateId, IsDeleted, GeneratedAt DESC)` | Non-unique | Danh sách lịch sử phân trang |
| History | `IX_History_TenantId` | `(TenantId)` | Non-unique | EF query filter |

**Index cho JSON query (ContextJson):**
- SQL Server: computed column + index nếu tra cứu theo 1 field phổ biến (vd. `invoiceId`)
- PostgreSQL: GIN index trên `ContextJson::jsonb`
- Chưa tạo mặc định — tạo khi biết field nào query thường xuyên (host-owned decision)

## 4. JSON Schema

### 4.1 State (trên NumberingSequence)

Platform không quy định nội dung — do hook `INumberingPolicy` quyết định. Ví dụ khi module hoá đơn đăng ký guard:

```json
{
  "lastInvoiceDate": "2026-12-05"
}
```

- Mặc định: `{}` (rỗng — không có hook)
- Mỗi `WriteState(stateField, contextField)` thêm 1 key
- Giá trị luôn là string (so sánh lexicographic trong Guard)
- Max size: lý thuyết `nvarchar(max)`, thực tế < 1KB

### 4.2 ContextJson (trên NumberingHistory)

Toàn bộ context dictionary caller truyền vào `Next()`. Platform lưu nguyên, không lọc:

```json
{
  "invoiceId": "d4f7a2b1-...",
  "invoiceDate": "2026-12-05",
  "createdBy": "user-9c3e-...",
  "UNIT": "HN"
}
```

- Mặc định: `{}` (caller không truyền context)
- Max size: lý thuyết `nvarchar(max)`, khuyến nghị < 4KB
- **Không lưu secret** — caller chịu trách nhiệm

## 5. Enum

### ResetCycle

| Giá trị DB | Tên | PeriodKey sinh ra |
|------------|-----|-------------------|
| `0` | None | `""` |
| `1` | Yearly | `"2026"` |
| `2` | Quarterly | `"2026-Q4"` |
| `3` | Monthly | `"2026-12"` |

Lưu `smallint` trong DB. C# enum trong code.

## 6. Vòng đời dữ liệu

| Bảng | Tạo | Sửa | Xoá |
|------|-----|-----|-----|
| Template | Admin tạo qua UI/API | Admin sửa format/cycle/step/history | Soft delete (`IsActive = false`). Không hard delete |
| Sequence | Tự động khi `Next()` gặp bộ (template, period, partition) mới | `Counter` tăng mỗi `Next()`. `SetCounter` do admin. `State` do hook | Không xoá. Period cũ giữ nguyên |
| History | Tự động khi `Next()` + `HistoryEnabled = true` | Không sửa (append-only) | Soft delete (`IsDeleted = true`). **Không hard delete** (ADR D12, NUM-BR-204) |

**Retention:**
- Template + Sequence: giữ vĩnh viễn (cấu hình hệ thống)
- History: giữ vĩnh viễn (audit trail). Scheduled cleanup row `IsDeleted = true` > N ngày: host-owned decision, chưa implement mặc định

## 7. Multi-tenancy

- Cả 3 bảng đều có `TenantId` → EF global query filter `WHERE TenantId = @ambient`
- `OrgId` trên Template + Sequence (denormalize) → filter thêm nếu host bật `IOrgEntity` scope
- `OrgId = Guid.Empty` (sentinel): chuỗi cấp khách thuê, không thuộc Org cụ thể — EF filter cho qua sentinel
- Dữ liệu Org A không nhìn thấy Org B trong cùng Tenant (đúng rule platform)

## 8. Migration

- Entity concrete + migration = **host-owned** (pattern Setting / Orgs)
- Platform cung cấp `IEntityTypeConfiguration<T>` và extension `ApplyPlatformNumbering<TTemplate, TSequence, THistory>()`
- Host tạo migration trong project `Sample/Migrations/` (hoặc tương đương)
- Bảng mặc định: schema `numbering`, tên `Templates` / `Sequences` / `History` — host có thể override qua `NumberingModelBuilderOptions`

## 9. Truy vết

| Artifact | Trace |
|----------|-------|
| Entity model | SAD NUM-CMP-001 §4.1 |
| Quyết định thiết kế | ADR D3 (3 entity), D4 (FK TemplateId), D5 (sentinel), D6 (PartitionKey), D7 (PeriodKey), D8 (Counter only), D11 (State JSON), D12 (History soft delete), D13 (ContextJson) |
| FR | NUM-FR-001..007 (template), NUM-FR-101..105 (generate), NUM-FR-201..204 (history) |
