---
id: "NUM-CMP-001"
kind: CMP
module: "NUM"
feature: "numbering"
version: "—"
status: Draft
traces:
  refines:
    - "NUM-FR-001"
    - "NUM-FR-008"
    - "NUM-FR-015"
---

# NUM-CMP-001 — Thiết kế Numbering

> Kiến trúc module NUM — dịch vụ sinh số tuần tự platform. Quyết định lớn → [ADR numbering-module](../_shared/adr/2026-12-05_platform_numbering-module.md).

## 1. Giới thiệu

- **NUM** là dịch vụ hạ tầng T2 Platform, cung cấp **một API duy nhất** `Next(templateKey, context)` để cấp mã/số hiệu tuần tự.
- Mọi module nghiệp vụ gọi NUM khi cần số (hoá đơn, hợp đồng, mã nhân viên…) — không tự sinh số.
- NUM là **stateless về nghiệp vụ**: nhận yêu cầu → tăng counter → trả số. Trạng thái bản ghi (nháp/chính thức/huỷ) thuộc module gọi.
- 3 entity: **NumberingTemplate** (mẫu số) · **NumberingSequence** (chuỗi đang chạy) · **NumberingHistory** (lịch sử sinh số, opt-in).

## 2. Mục tiêu & Ràng buộc kiến trúc

### Mục tiêu

| # | Mục tiêu |
|---|----------|
| G1 | Cấp số **tuần tự, duy nhất** trong phạm vi (tenant, org, template) — không trùng, không nhảy |
| G2 | Format **tuỳ biến** qua placeholder: built-in (`{SEQ}`, `{YYYY}`…) + context dictionary tự do |
| G3 | Reset counter **theo chu kỳ** (năm/quý/tháng) hoặc không reset — dùng period-based identity |
| G4 | Tách dãy counter theo **chiều phụ** (chi nhánh, phòng ban) qua partition key |
| G5 | **Extensible** qua hook declarative — module nghiệp vụ đưa logic validate/state vào cùng câu SQL atomic |
| G6 | Lịch sử sinh số **opt-in** per template, tra cứu theo context field |
| G7 | Hai kênh tích hợp: **DI interface** (in-process) + **HTTP API** (external) |

### Ràng buộc

| # | Ràng buộc | Nguồn |
|---|-----------|-------|
| C1 | Atomic tại DB — toàn bộ counter increment + guard + state update trong 1 statement (MERGE) | ADR D9 |
| C2 | Không huỷ, không xoá số — module nghiệp vụ đánh dấu huỷ hoặc clean data | NUM-BR-005 |
| C3 | Không quản trạng thái bản ghi (nháp/chính thức) | NUM-BR-007 |
| C4 | Entity concrete + migration = host-owned (pattern Setting/Orgs) | Platform convention |
| C5 | NUM không reference OrgStructure, không reference module nghiệp vụ | Decoupling |
| C6 | Org sở hữu template — không kế thừa System → Tenant → Org | ADR D2 |
| C7 | History chỉ soft delete, không hard delete | ADR D12 |

## 3. Stakeholder & Mối quan tâm

| Stakeholder | Mối quan tâm |
|-------------|-------------|
| Module nghiệp vụ (caller) | API đơn giản (`Next` + `SetCounter`), không cần biết cơ chế bên trong |
| Admin tenant/org | Quản lý template (tạo, sửa format, bật/tắt history), set counter khi migration |
| SA | Extensibility qua hook, không sửa core khi thêm logic nghiệp vụ |
| QC | Dãy số duy nhất, không nhảy, reset đúng chu kỳ |
| Vận hành | Tra cứu history để hậu kiểm số đã cấp cho entity nào |

## 4. Các góc nhìn kiến trúc

### 4.1 Entity model

```
NumberingTemplate                         NumberingSequence
├── Id (GUID, PK)        ◄── FK ─────────├── TemplateId (GUID)
├── TenantId (GUID)                       ├── TenantId (GUID)
├── OrgId (GUID, Empty=tenant-level)      ├── OrgId (GUID)
├── Key (nvarchar)                        ├── PeriodKey (nvarchar, ""=no reset)
├── Format (nvarchar)                     ├── PartitionKey (nvarchar, ""=no partition)
├── ResetCycle (enum)                     ├── Counter (bigint)
├── Step (int, default 1)                 ├── State (json, default '{}')
├── HistoryEnabled (bool)                 └── LastGeneratedAt (datetime)
├── Description (nvarchar)
│                                         Unique: (TemplateId, PeriodKey, PartitionKey)
│   Unique: (TenantId, OrgId, Key)

NumberingHistory (append-only, soft delete)
├── Id (bigint, identity)
├── TemplateId (GUID, FK)
├── TenantId, OrgId
├── PeriodKey, PartitionKey
├── Counter (bigint)
├── FormattedValue (nvarchar)
├── GeneratedAt (datetime UTC)
├── ContextJson (json)
├── IsDeleted (bool, default false)
└── DeletedAt (datetime, nullable)
```

**Quan hệ:**
- Template 1 ── * Sequence (1 template, N sequence rows — mỗi period+partition 1 row)
- Template 1 ── * History (khi HistoryEnabled = true)
- Sequence không FK đến History — history là side-effect, không phải constraint

**OrgId sentinel:** `Guid.Empty` cho chuỗi tenant-level (không thuộc org cụ thể). Unique constraint hoạt động bình thường (ADR D5).

### 4.2 Component

| Component | Trách nhiệm | Package | Trace |
|-----------|-------------|---------|-------|
| `NumberingTemplate` | Entity mẫu số (format, cycle, step, history flag) | `Platform.Numbering` | NUM-FR-001..007 |
| `NumberingSequence` | Entity chuỗi đang chạy (counter, state, period) | `Platform.Numbering` | NUM-FR-008..014 |
| `NumberingHistory` | Entity lịch sử (append-only, soft delete) | `Platform.Numbering` | NUM-FR-015..018 |
| `INumberingService` | DI interface cho module in-process | `Platform.Numbering.Abstractions` | G7 |
| `INumberingPolicy` | Hook declarative (Guard + WriteState) | `Platform.Numbering` | G5 |
| `NumberingEngine` | Core logic: resolve template → build MERGE → format | `Platform.Numbering` | G1–G6 |
| `NumberingController` | HTTP API | `Platform.Numbering.Api` | G7 |

### 4.3 Package structure

```
modules/numbering/
├── Platform.Numbering.Abstractions/
│   ├── INumberingService.cs          # NextAsync, SetCounterAsync, GetCurrentAsync
│   └── NumberingResult.cs            # Counter, FormattedValue, Context
├── Platform.Numbering/
│   ├── Entities/
│   │   ├── NumberingTemplate.cs
│   │   ├── NumberingSequence.cs
│   │   └── NumberingHistory.cs
│   ├── Enums/
│   │   ├── ResetCycle.cs             # None, Yearly, Quarterly, Monthly
│   │   └── CompareOp.cs             # LessThan, LessThanOrEqual, Equal, NotEqual
│   ├── Hooks/
│   │   ├── INumberingPolicy.cs       # Configure(NumberingRuleBuilder)
│   │   └── NumberingRuleBuilder.cs   # Guard, WriteState declarative API
│   ├── Services/
│   │   └── NumberingEngine.cs        # Core: resolve → MERGE → format
│   ├── Persistence/
│   │   └── INumberingStore.cs        # Internal store interface
│   └── Extensions/
│       ├── PlatformNumberingExtensions.cs   # AddPlatformNumbering()
│       └── PlatformNumberingBuilder.cs      # Fluent builder
├── Platform.Numbering.EntityFramework/
│   ├── Persistence/
│   │   └── NumberingStore.cs
│   ├── EntityConfigurations/
│   │   ├── NumberingTemplateConfiguration.cs
│   │   ├── NumberingSequenceConfiguration.cs
│   │   └── NumberingHistoryConfiguration.cs
│   └── Extensions/
│       └── NumberingEntityFrameworkExtensions.cs   # UseEntityFramework()
└── Platform.Numbering.Api/
    ├── Controllers/
    │   ├── NumberingTemplateController.cs    # Template CRUD
    │   ├── NumberingController.cs           # Next, SetCounter, GetCurrent
    │   └── NumberingHistoryController.cs    # Query, SoftDelete
    └── Extensions/
        └── NumberingApiExtensions.cs        # UseHttpApi()
```

### 4.4 Luồng Next() — sequence diagram

```
Caller                    NumberingEngine              DB
  │                             │                       │
  ├─ NextAsync(key, part, ctx)  │                       │
  │ ──────────────────────────► │                       │
  │                             ├─ Query template       │
  │                             │  by (tenant, org, key)│
  │                             │ ─────────────────────►│
  │                             │ ◄─────────────────────│
  │                             │                       │
  │                             ├─ Compute periodKey    │
  │                             │  (date + resetCycle   │
  │                             │   + SET timezone)     │
  │                             │                       │
  │                             ├─ Resolve policy       │
  │                             │  (INumberingPolicy    │
  │                             │   keyed by templateKey)│
  │                             │                       │
  │                             ├─ Build MERGE SQL      │
  │                             │  ┌─ ON: templateId,   │
  │                             │  │  periodKey,        │
  │                             │  │  partitionKey      │
  │                             │  ├─ MATCHED + guard:  │
  │                             │  │  UPDATE counter    │
  │                             │  │  + state           │
  │                             │  └─ NOT MATCHED:      │
  │                             │     INSERT counter=   │
  │                             │     step, init state  │
  │                             │                       │
  │                             ├─ historyEnabled?      │
  │                             │  ├─ false: MERGE only │
  │                             │  │ ─────────────────► │ ← 1 statement
  │                             │  └─ true: BEGIN TRAN  │
  │                             │     MERGE + INSERT    │
  │                             │     history           │
  │                             │     COMMIT            │
  │                             │ ─────────────────────►│ ← 2 statements
  │                             │ ◄─────────────────────│   same transaction
  │                             │                       │
  │                             ├─ Format string        │
  │                             │  (replace placeholders│
  │                             │   built-in + context) │
  │                             │                       │
  │ ◄──────────────────────────┤                       │
  │  NumberingResult             │                       │
  │  { Counter, FormattedValue } │                       │
```

### 4.5 API endpoints

```
Numbering API
│
├── Template CRUD
│   POST   /api/v1/numbering/templates              Tạo template
│   GET    /api/v1/numbering/templates               Danh sách (paged)
│   GET    /api/v1/numbering/templates/{id}          Chi tiết
│   PUT    /api/v1/numbering/templates/{id}          Cập nhật
│   DELETE /api/v1/numbering/templates/{id}          Soft delete
│
├── Core
│   POST   /api/v1/numbering/next                    Cấp số
│   PUT    /api/v1/numbering/counter                 Set counter
│   GET    /api/v1/numbering/counter?key=...         Counter hiện tại
│
└── History
    GET    /api/v1/numbering/history?key=...&contextField=...&contextValue=...
    │                                                Tra cứu theo context field
    GET    /api/v1/numbering/history?key=...         Danh sách (paged)
    POST   /api/v1/numbering/history/{id}/delete     Soft delete
```

### 4.6 DI interface

```csharp
public interface INumberingService
{
    Task<NumberingResult> NextAsync(
        string templateKey,
        string? partition = null,
        Dictionary<string, string>? context = null,
        CancellationToken ct = default);

    Task SetCounterAsync(
        string templateKey,
        long value,
        string? periodKey = null,
        string? partition = null,
        bool force = false,
        CancellationToken ct = default);

    Task<long> GetCurrentAsync(
        string templateKey,
        string? periodKey = null,
        string? partition = null,
        CancellationToken ct = default);

    Task<NumberingHistoryResult?> FindByContextAsync(
        string templateKey,
        string contextField,
        string contextValue,
        CancellationToken ct = default);

    Task SoftDeleteHistoryAsync(
        long historyId,
        CancellationToken ct = default);
}
```

### 4.7 Hook — INumberingPolicy

```csharp
public interface INumberingPolicy
{
    void Configure(NumberingRuleBuilder rules);
}

public class NumberingRuleBuilder
{
    /// Điều kiện phải đúng → SQL WHERE trong MERGE.
    /// Guard fail → affected=0 → GuardException.
    public NumberingRuleBuilder Guard(
        string stateField, CompareOp op, string contextField);

    /// Sau increment → SQL SET JSON_MODIFY trong MERGE.
    public NumberingRuleBuilder WriteState(
        string stateField, string contextField);

    /// Sau increment → SQL SET JSON_MODIFY timestamp.
    public NumberingRuleBuilder WriteStateTimestamp(string stateField);
}
```

**Cơ chế:** Hook khai báo declarative (data) → platform đọc danh sách rules → sinh SQL (Guard → `WHEN MATCHED AND ...`, WriteState → `JSON_MODIFY` trong SET) → tất cả trong 1 MERGE atomic. Chi tiết: [ADR D10](../../_shared/adr/2026-12-05_platform_numbering-module.md).

**Đăng ký:** Module implement `INumberingPolicy`, đăng ký DI keyed theo template key:

```csharp
services.AddKeyedSingleton<INumberingPolicy>("INVOICE", new InvoiceNumberingPolicy());
```

Module không đăng ký policy → MERGE chạy không có guard, State luôn `{}`.

### 4.8 MERGE SQL — ví dụ có policy

```sql
MERGE NumberingSequence AS t
USING (SELECT @templateId, @period, @partition)
   AS s(TemplateId, PeriodKey, PartitionKey)
ON  t.TemplateId   = s.TemplateId
AND t.PeriodKey     = s.PeriodKey
AND t.PartitionKey  = s.PartitionKey

WHEN MATCHED
     AND JSON_VALUE(t.State, '$.lastInvoiceDate') < @invoiceDate
THEN UPDATE SET
    Counter         = Counter + @step,
    State           = JSON_MODIFY(t.State, '$.lastInvoiceDate', @invoiceDate),
    LastGeneratedAt = GETUTCDATE()

WHEN NOT MATCHED THEN
    INSERT (TemplateId, TenantId, OrgId, PeriodKey, PartitionKey,
            Counter, State, LastGeneratedAt)
    VALUES (@templateId, @tenantId, @orgId, @period, @partition,
            @step,
            JSON_MODIFY('{}', '$.lastInvoiceDate', @invoiceDate),
            GETUTCDATE())

OUTPUT $action, inserted.Counter;
```

## 5. Mối quan tâm xuyên suốt

### 5.1 Concurrency

- **D1 Atomic MERGE** — 1 SQL statement, DB tự serialize qua row-level X-lock (ADR D9)
- Lock duration: ~0.1ms cho 1 statement. Request khác cùng sequence chờ ở MERGE, khác sequence không bị ảnh hưởng
- Yêu cầu: unique index trên `(TemplateId, PeriodKey, PartitionKey)` để MERGE seek đúng 1 row → row lock, không escalate

### 5.2 Timezone

- Current period tính theo **tenant timezone** lấy từ module SET
- Không có cấu hình SET → fallback **UTC**
- Chưa hỗ trợ per-org timezone (YAGNI — mở rộng sau nếu cần)

### 5.3 Multi-tenancy

- Template và Sequence đều có `TenantId` + `OrgId` → EF global query filter
- OrgId = `Guid.Empty` cho chuỗi tenant-level (sentinel pattern)
- NUM không reference module Org/Tenant — chỉ lưu ID

### 5.4 History & soft delete

- History ghi mỗi lần `Next()` nếu template bật `HistoryEnabled`
- Soft delete: `IsDeleted = true`, `DeletedAt = now()` — không hard delete
- ContextJson lưu toàn bộ context dictionary caller truyền
- Tra cứu: `FindByContextAsync(key, contextField, contextValue)` → JSON query

### 5.5 Bảo mật

- Template CRUD theo quyền admin tenant/org (permission keys: `Numbering.Template.Manage`)
- `Next()` theo quyền module nghiệp vụ (vd. `Invoice.Create` → gọi `Next()`)
- `SetCounter` chỉ admin (permission: `Numbering.Counter.Manage`)
- History query theo quyền đọc (`Numbering.History.View`)
- ContextJson không lưu secret — caller chịu trách nhiệm không truyền token/password

## 6. Tóm tắt quyết định kiến trúc

Chi tiết: [ADR numbering-module](../_shared/adr/2026-12-05_platform_numbering-module.md).

| # | Quyết định | Tóm tắt |
|---|-----------|---------|
| D1 | Module name | `Platform.Numbering` — folder `modules/numbering/` |
| D2 | Ownership | Org độc lập, không kế thừa 3 tầng |
| D3 | Entity model | Template + Sequence + History |
| D4 | Sequence identity | FK `TemplateId` + `PeriodKey` + `PartitionKey` |
| D5 | org_id NULL | Sentinel `Guid.Empty` |
| D6 | Partition | `PartitionKey` (string) — caller truyền, thường OrgUnit ID |
| D7 | Period reset | PeriodKey derived from date + ResetCycle → new row = new counter |
| D8 | Counter only | Không có Seed — chỉ Counter + SetCounter |
| D9 | Concurrency | D1 Atomic MERGE — 1 statement, row-level lock |
| D10 | Hook | `INumberingPolicy` declarative → Guard + WriteState → SQL |
| D11 | State column | JSON trên Sequence — hook guard/state data |
| D12 | History | Append-only, soft delete, on/off per template |
| D13 | History context | ContextJson = full context dictionary |
| D14 | History query | `FindByContextAsync` — JSON field query |
| D15 | Timezone | SET module, fallback UTC |
| D16 | Placeholder | Built-in (SEQ, date) + context dict tự do |
| D17 | Integration | DI `INumberingService` + HTTP API |
| D18 | SetCounter | Thao tác duy nhất điều chỉnh counter |

## 7. Rủi ro & Nợ kỹ thuật

| # | Rủi ro / Nợ | Mitigation | Mức |
|---|-------------|------------|-----|
| R1 | JSON query trên ContextJson chậm khi history lớn | Index trên `(TemplateId, IsDeleted)` + GIN index trên ContextJson nếu Postgres; SQL Server: computed column + index nếu cần | Trung bình |
| R2 | MERGE syntax khác giữa SQL Server và PostgreSQL | Platform abstraction layer trong `NumberingStore`; PostgreSQL dùng `INSERT ... ON CONFLICT` | Thấp |
| R3 | Hook Guard quá phức tạp không diễn đạt được bằng declarative | Mở rộng `NumberingRuleBuilder` thêm operation; hoặc nâng lên Expression tree nếu cần | Thấp |
| R4 | Per-org timezone chưa hỗ trợ | Ghi TBD — mở rộng khi có yêu cầu | Thấp |
| R5 | History table phình khi nhiều module bật | Scheduled cleanup (soft delete > N ngày → archive/purge) — chưa implement | Trung bình |

## 8. Phê duyệt

_(chờ review)_
