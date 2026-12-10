# ADR — Module sinh số tuần tự (`Platform.Numbering`)

> **Trạng thái:** 🟡 **Proposed** (2026-12-05).
> **Ngày:** 2026-12-05
> **Loại:** Infrastructure service / Module Atomic (Abstractions + Core + Persistence + Api)
> **Liên quan:** [Orgs module](./2026-10-17_platform_orgs-module.md) (🟢 — OrgId trên template/sequence), [OrgStructure module](./2026-10-17_platform_orgstructure-module.md) (🟡 — PartitionKey thường là OrgUnit ID), [Setting module](./2026-08-07_platform_tenants-module.md) (timezone)
> **Phạm vi:** Dịch vụ **sinh số tuần tự** dùng chung cho mọi module nghiệp vụ. API duy nhất `Next(templateKey, context)` — module gọi khi cần mã/số hiệu, không tự sinh số. Entity: `NumberingTemplate` (mẫu số) + `NumberingSequence` (chuỗi đang chạy) + `NumberingHistory` (lịch sử, opt-in).
> **Ngoài phạm vi:** Trạng thái bản ghi (nháp/chính thức/huỷ) → module nghiệp vụ. Nhật ký kiểm toán → AUD. Số do bên ngoài cấp (HĐĐT qua EIV) → không qua NUM. Logic hậu kiểm/đối soát → module nghiệp vụ.

---

## 1. Bối cảnh

### 1.1 Nhu cầu

Mọi phần mềm doanh nghiệp cần sinh mã/số hiệu tuần tự: mã hoá đơn, số hợp đồng, mã nhân viên, số phiếu nhập kho… Hiện tại mỗi module tự sinh → logic trùng lặp, không nhất quán, không kiểm soát format.

### 1.2 Vị trí trong platform

```
Root
  └── Tenant
        └── Org                    ← template thuộc Org (không kế thừa)
              ├── OrgStructure     ← PartitionKey tách dãy theo đơn vị (nếu cần)
              └── Module nghiệp vụ ← gọi NUM.Next() khi cần số
```

NUM là **dịch vụ hạ tầng T2** — không chứa nghiệp vụ, chỉ cung cấp cơ chế sinh số. Module nghiệp vụ là caller.

### 1.3 Platform đã có

| Thành phần | Liên quan NUM |
|------------|---------------|
| `IOrgEntity` / `ITenantEntity` | Template + Sequence có `TenantId` + `OrgId` |
| Module SET (cài đặt) | Timezone cho tính period reset |
| Module ORG (tổ chức) | OrgId trên template — nguồn sở hữu |
| Module OST (cơ cấu tổ chức) | PartitionKey thường là OrgUnit ID — NUM không reference OST |

---

## 2. Vấn đề

| # | Vấn đề | Hệ quả |
|---|--------|--------|
| P1 | Module nghiệp vụ tự sinh số | Logic trùng, format không nhất quán, khó kiểm soát |
| P2 | Concurrency — 2 request cùng lúc cùng chuỗi | Trùng số hoặc nhảy số nếu không serialize |
| P3 | Reset theo chu kỳ — phát hiện sang kỳ mới | Phải so sánh timestamp, dễ sai timezone |
| P4 | Tách dãy theo đơn vị (chi nhánh/phòng ban) | Không có cơ chế platform → module tự invent |
| P5 | Lịch sử sinh số — số đã cấp cho entity nào | Không có dấu vết → không hậu kiểm được |
| P6 | Mở rộng logic validate (vd. ngày hoá đơn tăng dần) | Nếu hardcode trong core → không tái sử dụng |

---

## 3. Ràng buộc

| # | Ràng buộc |
|---|-----------|
| C1 | **Atomic tại DB** — counter increment + guard + state update trong 1 MERGE statement |
| C2 | **Không huỷ, không xoá số** — module nghiệp vụ đánh dấu huỷ hoặc clean data, giữ số |
| C3 | **Stateless về nghiệp vụ** — NUM không biết bản ghi nháp/chính thức/huỷ |
| C4 | **Mọi module gọi NUM** — không tự sinh số |
| C5 | **Entity concrete + migration = host-owned** (pattern Setting / Orgs) |
| C6 | **NUM không reference OrgStructure** — PartitionKey là string tự do, NUM không biết OrgUnit |
| C7 | **History chỉ soft delete** — không hard delete |
| C8 | **Template thuộc Org** — không kế thừa System → Tenant → Org |

---

## 4. Phương án đã cân nhắc

### 4.1 Ownership model

| # | Phương án | Ưu | Nhược |
|---|-----------|-----|-------|
| A1 | 3 tầng System → Tenant → Org (giống SET) | Ít cấu hình lặp | Phức tạp: resolution chain |
| A2 | Tenant + Org | Đơn giản hơn A1 | Vẫn có tầng tenant |
| **A3** | **Org-only — Org sở hữu template** | **Đơn giản nhất, đúng rule "Org sở hữu dữ liệu"** | Mỗi Org tự tạo template |

**Chọn A3.** Template numbering là cấu hình mang tính nghiệp vụ (format hoá đơn khác nhau giữa các Org), không phải cấu hình hệ thống. Org tự quản.

### 4.2 Sequence identity

| # | Phương án | Ưu | Nhược |
|---|-----------|-----|-------|
| B1 | 3 chiều (tenant, org, key) | Đơn giản | Caller tự encode chi nhánh vào key → lặp template |
| **B2** | **4 chiều (templateId, periodKey, partitionKey)** | **1 template, N partition tách counter** | Thêm 1 cột partitionKey |

**Chọn B2.** PartitionKey cho phép 1 template phục vụ N đơn vị (chi nhánh, phòng ban) mà admin chỉ tạo 1 template.

### 4.3 Concurrency

| # | Phương án | Throughput | Phức tạp | Gap-free |
|---|-----------|-----------|----------|----------|
| **D1** | **Atomic MERGE (UPDATE+OUTPUT trong 1 statement)** | **Cao (DB optimize row lock)** | **Thấp** | **✔** |
| D2 | Pessimistic row lock (SELECT FOR UPDATE → UPDATE) | Trung bình | Trung bình | ✔ |
| D3 | Optimistic (rowversion + retry) | Thấp dưới contention | Cao (retry loop) | ✔ nhưng latency spike |
| D4 | Pre-allocate batch | Rất cao | Rất cao | ✘ gap khi crash |

**Chọn D1.** Numbering sequence là hot row (mọi request đụng cùng 1 row). D3 optimistic gây retry storm dưới contention. D1 đơn giản nhất và DB serialize tốt nhất cho 1 row — lock duration ~0.1ms.

### 4.4 Reset mechanism

| # | Phương án | Ưu | Nhược |
|---|-----------|-----|-------|
| R1 | LastPeriod field + so sánh khi Next() | 1 row per sequence | Reset logic phức tạp trong MERGE |
| **R2** | **Period thành part of identity** — PeriodKey trong composite key | **Không cần reset logic — period mới = row mới = counter bắt đầu từ 0** | Nhiều row hơn (bounded: 12/năm/template) |

**Chọn R2.** Loại bỏ hoàn toàn: Seed field, reset detection logic, so sánh LastPeriod. Period mới → MERGE NOT MATCHED → INSERT counter = step. Đơn giản hơn R1 đáng kể.

### 4.5 Hook mechanism

| # | Phương án | Sinh SQL? | Atomic? |
|---|-----------|----------|---------|
| H1 | C# delegate/lambda (BeforeNext/AfterNext) | ✘ opaque | ✘ chạy ngoài MERGE |
| H2 | LINQ Expression tree | △ EF giới hạn | △ |
| **H3** | **Declarative rules (Guard + WriteState)** | **✔ map 1:1 sang SQL** | **✔ trong cùng MERGE** |

**Chọn H3.** Rules là data — platform duyệt danh sách, map Guard → WHERE clause, WriteState → JSON_MODIFY trong SET. Toàn bộ trong 1 MERGE statement.

### 4.6 History

| # | Phương án | Ưu | Nhược |
|---|-----------|-----|-------|
| L1 | CDC (Change Data Capture) | Zero overhead trên transaction | Async 1–5s delay, không có context đầy đủ, SQL Server specific, retention 3 ngày |
| L2 | Domain event | MERGE thuần D1, event async | Delay vài ms, handler fail → thiếu history |
| **L3** | **Explicit INSERT trong cùng transaction** | **Tức thì, context đầy đủ, cross-DB** | +0.05ms (1 INSERT append-only, row lock) |

**Chọn L3.** History cần context đầy đủ (invoiceId, userId…) và tức thì (hậu kiểm ngay sau sinh số). Transaction chỉ lock 1 row Sequence + 1 row mới History — không lock bảng. Opt-in per template qua `HistoryEnabled`.

---

## 5. Quyết định

| # | Quyết định | Chi tiết |
|---|-----------|---------|
| D1 | Module / package | **`Platform.Numbering`** — folder `modules/numbering/`. Satellite: `Platform.Numbering.Abstractions`, `Platform.Numbering.EntityFramework`, `Platform.Numbering.Api` |
| D2 | Ownership | **Org-only** — template thuộc Org, không kế thừa System/Tenant. OrgId = `Guid.Empty` cho chuỗi tenant-level (sentinel) |
| D3 | Entity model | **3 entity:** `NumberingTemplate` (mẫu số) + `NumberingSequence` (chuỗi) + `NumberingHistory` (lịch sử opt-in) |
| D4 | Sequence identity | **Composite unique:** `(TemplateId, PeriodKey, PartitionKey)`. FK `TemplateId` → `NumberingTemplate.Id` (GUID, stable) |
| D5 | org_id NULL | **Sentinel `Guid.Empty`** cho chuỗi không thuộc Org cụ thể. Unique constraint hoạt động bình thường |
| D6 | Partition | **`PartitionKey`** (nvarchar, default `""`) — caller truyền, thường là OrgUnit ID. NUM không reference OrgStructure |
| D7 | Period reset | **Period thành part of identity.** `PeriodKey` derived từ date + `ResetCycle` (None/Yearly/Quarterly/Monthly). Period mới → MERGE NOT MATCHED → INSERT row mới, counter bắt đầu từ step |
| D8 | Counter only | **Không có Seed field.** Chỉ `Counter` (bigint). Reset = period mới = counter mới. Thao tác duy nhất: `SetCounter` |
| D9 | Concurrency | **D1 Atomic MERGE** — 1 SQL statement. DB row-level X-lock. Lock ~0.1ms. Yêu cầu unique index trên D4 |
| D10 | Hook | **`INumberingPolicy`** — declarative: `Guard(stateField, op, contextField)` → SQL WHERE, `WriteState(stateField, contextField)` → SQL JSON_MODIFY. Tất cả trong cùng MERGE |
| D11 | State | **`State` column (JSON, default `{}`)** trên `NumberingSequence`. Hook Guard đọc, WriteState ghi — platform không biết nội dung |
| D12 | History | **Append-only, soft delete.** `HistoryEnabled` (bool) trên template. Bật → INSERT history trong cùng transaction với MERGE. Tắt → MERGE thuần (1 statement) |
| D13 | History context | **`ContextJson`** (JSON) lưu toàn bộ context dictionary caller truyền vào `Next()`. Mọi key-value đều lưu, bất kể có dùng cho format/guard hay không |
| D14 | History query | **`FindByContextAsync(key, contextField, contextValue)`** — query JSON field. Vd: tìm số đã cấp cho invoiceId X |
| D15 | Timezone | **Từ SET module** (tenant timezone). Không có setting → fallback **UTC**. Chưa hỗ trợ per-org timezone |
| D16 | Placeholder | **Built-in:** `{SEQ}` / `{SEQ:N}`, `{YYYY}`, `{YY}`, `{MM}`, `{DD}`, `{QQ}`. **Custom:** mọi placeholder khác lấy từ context dict. Thiếu → lỗi rõ ràng |
| D17 | Integration | **DI:** `INumberingService` (Abstractions package nhẹ, không kéo DB). **HTTP:** `Platform.Numbering.Api` (opt-in) |
| D18 | SetCounter | Thao tác duy nhất điều chỉnh counter. Mặc định **chặn** khi value < counter hiện tại. `force: true` cho qua — hook `INumberingPolicy` có thể override qua Guard |

### 5.1 MERGE SQL — cơ chế chi tiết

**Không có policy, không có history (đơn giản nhất):**

```sql
MERGE NumberingSequence AS t
USING (SELECT @templateId, @period, @partition)
   AS s(TemplateId, PeriodKey, PartitionKey)
ON  t.TemplateId   = s.TemplateId
AND t.PeriodKey     = s.PeriodKey
AND t.PartitionKey  = s.PartitionKey

WHEN MATCHED THEN
    UPDATE SET Counter = Counter + @step, LastGeneratedAt = GETUTCDATE()

WHEN NOT MATCHED THEN
    INSERT (TemplateId, TenantId, OrgId, PeriodKey, PartitionKey, Counter, State, LastGeneratedAt)
    VALUES (@templateId, @tenantId, @orgId, @period, @partition, @step, '{}', GETUTCDATE())

OUTPUT $action, inserted.Counter;
```

**Có policy (Guard + WriteState):**

Guard → `WHEN MATCHED AND <guard>`. WriteState → `JSON_MODIFY` trong SET.

```sql
WHEN MATCHED
     AND JSON_VALUE(t.State, '$.lastInvoiceDate') < @invoiceDate    -- Guard
THEN UPDATE SET
    Counter         = Counter + @step,
    State           = JSON_MODIFY(t.State, '$.lastInvoiceDate', @invoiceDate),  -- WriteState
    LastGeneratedAt = GETUTCDATE()
```

Guard fail → `WHEN MATCHED AND ...` không match → no output → platform detect affected=0 + row exists → `GuardException`.

**Có history (transaction):**

```sql
BEGIN TRAN

  DECLARE @result TABLE (Action NVARCHAR(10), Counter BIGINT);

  MERGE NumberingSequence AS t ...
  OUTPUT $action, inserted.Counter INTO @result;

  INSERT INTO NumberingHistory
      (TemplateId, TenantId, OrgId, PeriodKey, PartitionKey,
       Counter, FormattedValue, GeneratedAt, ContextJson, IsDeleted)
  SELECT @templateId, @tenantId, @orgId, @period, @partition,
         r.Counter, @formatted, GETUTCDATE(), @contextJson, 0
  FROM @result r;

COMMIT
```

Transaction lock: 1 row Sequence (MERGE) + 1 row mới History (INSERT append). Không lock bảng. Tổng ~0.2ms.

### 5.2 Hook ví dụ — module hoá đơn

```csharp
// Module hoá đơn: số tuần tự + ngày tăng dần (quy định pháp lý)
public class InvoiceNumberingPolicy : INumberingPolicy
{
    public void Configure(NumberingRuleBuilder rules)
    {
        rules
            .Guard("lastInvoiceDate", CompareOp.LessThan, "invoiceDate")
            .WriteState("lastInvoiceDate", "invoiceDate");
    }
}

// Đăng ký
services.AddKeyedSingleton<INumberingPolicy>("INVOICE", new InvoiceNumberingPolicy());

// Gọi
var number = await numbering.NextAsync("INVOICE",
    partition: "unit-hn",
    context: new Dictionary<string, string>
    {
        ["UNIT"] = "HN",                          // placeholder format
        ["invoiceDate"] = "2026-12-05",            // guard + state
        ["invoiceId"] = "d4f7a2b1-...",            // history context
        ["createdBy"] = "user-9c3e-..."            // history context
    });
// → "INV-HN-2026-00042"
```

### 5.3 PeriodKey — cách tính

| ResetCycle | PeriodKey | Ví dụ (2026-12-05, timezone Asia/Ho_Chi_Minh) |
|------------|-----------|-----------------------------------------------|
| None | `""` | `""` — 1 sequence vĩnh viễn |
| Yearly | `"YYYY"` | `"2026"` |
| Quarterly | `"YYYY-QN"` | `"2026-Q4"` |
| Monthly | `"YYYY-MM"` | `"2026-12"` |

Timezone lấy từ SET module (tenant timezone). Không có → UTC.

### 5.4 Host compose

```csharp
// Program.cs hoặc extension
builder.AddPlatformNumbering()
    .UseEntityFramework<TenantUnitOfWork>()
    .UseHttpApi();                              // opt-in HTTP

// Module nghiệp vụ đăng ký policy (nếu cần)
builder.Services.AddKeyedSingleton<INumberingPolicy>("INVOICE", new InvoiceNumberingPolicy());
```

### 5.5 Package dependency

| Package | Được reference | Không reference |
|---------|----------------|-----------------|
| `Platform.Numbering.Abstractions` | BCL | Numbering core, EF, ASP.NET |
| `Platform.Numbering` | Domain, Abstractions | OrgStructure, module nghiệp vụ |
| `Platform.Numbering.EntityFramework` | `Platform.Numbering`, ORM EF | module nghiệp vụ, Api |
| `Platform.Numbering.Api` | `Platform.Numbering`, ASP.NET | — |
| Module nghiệp vụ | **Abstractions only** (`INumberingService`) | `Platform.Numbering` runtime |

---

## 6. Hệ quả

### Tích cực

- **Một API thống nhất** cho mọi module — không tự sinh số
- **Atomic tại DB** — không trùng, không nhảy
- **Extensible** qua hook declarative — module thêm logic mà không sửa core
- **History opt-in** — dấu vết đầy đủ khi cần hậu kiểm
- **Partition** — tách dãy theo đơn vị mà không nhân template

### Chi phí

- Thêm module + 4 package NuGet
- Host compose thêm `AddPlatformNumbering()`
- Module nghiệp vụ reference `Platform.Numbering.Abstractions` (nhẹ)

### Rủi ro

| Rủi ro | Mitigation |
|--------|------------|
| JSON query trên ContextJson chậm khi history lớn | Index + scheduled cleanup row đã soft delete |
| MERGE syntax khác giữa SQL Server / PostgreSQL | Abstraction trong NumberingStore; PostgreSQL dùng INSERT ON CONFLICT |
| Declarative hook không đủ cho logic phức tạp | Mở rộng NumberingRuleBuilder; hoặc Expression tree |
| History table phình | Scheduled cleanup soft deleted > N ngày |

---

## 7. Confirm

_(chờ review — Proposed)_

| # | Câu hỏi | Trả lời |
|---|---------|---------|
| Q1 | Accept D1–D18, C1–C8? | Proposed — chờ chốt |
| Q2 | Tên package | `Platform.Numbering`, `Platform.Numbering.Abstractions`, `Platform.Numbering.EntityFramework`, `Platform.Numbering.Api` |
| Q3 | Facade | `INumberingService` (Abstractions — DI), `NumberingController` (Api — HTTP) |
| Q4 | Ownership | Org-only, sentinel `Guid.Empty` cho tenant-level |
| Q5 | Concurrency | D1 Atomic MERGE |
| Q6 | Reset | PeriodKey trong identity — không có Seed |
| Q7 | Hook | Declarative Guard + WriteState → SQL |
| Q8 | History | Append-only, soft delete, opt-in per template |

---

## 8. Test cases *(khi implement)*

### 8.1 Core — Next()

| # | Case | Expect |
|---|------|--------|
| T1 | Next() lần đầu (chưa có sequence row) | MERGE INSERT, counter = step (default 1) |
| T2 | Next() lần 2 cùng template/period/partition | Counter = previous + step |
| T3 | Next() sang period mới (vd. tháng mới) | MERGE INSERT row mới, counter reset về step |
| T4 | Next() 2 request đồng thời cùng sequence | Không trùng số, không nhảy |
| T5 | Next() partition khác → counter độc lập | 2 partition, 2 counter riêng |
| T6 | Next() OrgId = Guid.Empty (tenant-level) | Hoạt động bình thường |

### 8.2 Hook — Guard + WriteState

| # | Case | Expect |
|---|------|--------|
| T7 | Guard pass (vd. invoiceDate > lastInvoiceDate) | Counter tăng, state cập nhật |
| T8 | Guard fail (vd. invoiceDate ≤ lastInvoiceDate) | GuardException, counter không đổi |
| T9 | WriteState cập nhật JSON state | State trên sequence row đúng giá trị mới |
| T10 | Không có policy → MERGE không có guard | Counter tăng bình thường, State = {} |

### 8.3 History

| # | Case | Expect |
|---|------|--------|
| T11 | HistoryEnabled = true → Next() | History row được tạo với ContextJson đầy đủ |
| T12 | HistoryEnabled = false → Next() | Không có history row |
| T13 | FindByContextAsync("invoiceId", "X") | Trả đúng history row |
| T14 | SoftDeleteHistory(id) | IsDeleted = true, DeletedAt set |
| T15 | FindByContextAsync không trả row đã soft delete | Lọc IsDeleted = false |

### 8.4 Template CRUD

| # | Case | Expect |
|---|------|--------|
| T16 | Tạo template cùng Key trong cùng (tenant, org) | Reject unique violation |
| T17 | Sửa format template | Sequence hiện có không bị ảnh hưởng |
| T18 | SetCounter(value) khi value ≥ counter | Accept |
| T19 | SetCounter(value) khi value < counter, force = false | Reject |
| T20 | SetCounter(value) khi value < counter, force = true | Accept |

### 8.5 Format

| # | Case | Expect |
|---|------|--------|
| T21 | Format có placeholder built-in + context | Chuỗi đúng |
| T22 | Format có placeholder mà context thiếu | Lỗi rõ ràng |
| T23 | {SEQ:5} với counter = 42 | "00042" |

---

## 9. Kế hoạch triển khai

| Phase | Việc | Done khi | Phụ thuộc |
|-------|------|----------|-----------|
| 0 | Confirm §7 (D1–D18, C1–C8) | Accepted | — |
| 1 | **Abstractions** `INumberingService` + `NumberingResult` | Build | 0 |
| 2 | **Core** NumberingEngine + INumberingPolicy + entities + NumberingRuleBuilder | T1–T6, T7–T10, T21–T23 | 1 |
| 3 | **EntityFramework** NumberingStore + configurations + MERGE SQL | T4 (concurrency), T1–T3 integration | 2 |
| 4 | **History** trong transaction + FindByContextAsync | T11–T15 | 3 |
| 5 | **Api** HTTP controllers + Template CRUD | T16–T20, HTTP | 2 |
| 6 | **Sample** host compose + migration | F5 chạy Swagger | 3, 5 |
| 7 | Skill `numbering-dotnet` + README module | Docs | 6 |

---

## 10. Trạng thái

| Mục | Giá trị |
|-----|---------|
| Decision | 🟡 **Proposed** 2026-12-05 |
| Implementation | 🔴 Chưa bắt đầu |
| Blocked by | Confirm §7 |
| Unblocks | Module nghiệp vụ cần sinh số tuần tự |
| Owner | Platform |
