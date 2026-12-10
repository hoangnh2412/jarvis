---
id: "NUM-API-001"
kind: API
module: "NUM"
feature: "numbering"
version: "—"
status: Draft
traces:
  refines:
    - "NUM-CMP-001"
    - "NUM-FR-001"
    - "NUM-FR-101"
    - "NUM-FR-201"
---

# NUM-API-001 — API Spec · Numbering

> Đặc tả HTTP API module NUM. Quyền truy cập theo Bearer JWT + header `X-Org-Id`. Response bọc `BaseResponse<T>`. Lỗi nghiệp vụ trả 422 với `code` từ `IErrorCode`. DI interface (`INumberingService`) xem SAD §4.6.

## 1. Tổng quan

| Mục | Giá trị |
|-----|---------|
| Base path | `/api/v1/numbering` |
| Auth | Bearer JWT |
| Scope header | `X-Org-Id` (bắt buộc) — template thuộc Org |
| Response | `BaseResponse<T>` — `code`, `error`, `data`, `traceId`, `timestamp` |
| Pagination | `page` (1-based), `size` (default 10), response `totalCount` + `items` |
| Naming | camelCase JSON |

## 2. Mã lỗi (IErrorCode)

Họ mã **975xx** — module Numbering.

| Code | Tên | Mô tả | HTTP |
|------|-----|-------|------|
| `97501` | `TemplateNotFound` | Mẫu số không tồn tại | 404 |
| `97502` | `TemplateDuplicate` | Khoá đã tồn tại trong tổ chức | 409 |
| `97503` | `TemplateInactive` | Mẫu số đã vô hiệu hoá, không cấp số được | 422 |
| `97504` | `FormatMissingSEQ` | Format phải chứa placeholder `{SEQ}` | 422 |
| `97505` | `PlaceholderMissing` | Thiếu giá trị cho placeholder `{X}` | 422 |
| `97506` | `GuardFailed` | Điều kiện hook không thoả | 422 |
| `97507` | `CounterTooLow` | Giá trị counter nhỏ hơn vị trí hiện tại (cần `force`) | 422 |
| `97508` | `SequenceNotFound` | Chuỗi không tồn tại | 404 |
| `97509` | `HistoryNotFound` | Bản ghi lịch sử không tồn tại | 404 |
| `97510` | `HistoryAlreadyDeleted` | Bản ghi đã xoá mềm rồi | 422 |
| `97511` | `StepInvalid` | Bước nhảy phải > 0 | 422 |

## 3. Endpoints

### 3.1 Template — CRUD

---

#### `POST /api/v1/numbering/templates` — Tạo mẫu số

**FR:** NUM-FR-001 · **Permission:** `Numbering.Template.Manage`

**Request body:**

```json
{
  "key": "INVOICE",
  "format": "HD-{YYYY}-{SEQ:5}",
  "resetCycle": "yearly",
  "step": 1,
  "historyEnabled": true,
  "description": "Mã hoá đơn bán hàng"
}
```

| Field | Type | Required | Validation |
|-------|------|----------|------------|
| `key` | string | ✔ | 1–100 ký tự, uppercase, unique trong (tenant, org) |
| `format` | string | ✔ | 1–500 ký tự, phải chứa `{SEQ}` hoặc `{SEQ:N}` |
| `resetCycle` | enum | ✔ | `none` / `yearly` / `quarterly` / `monthly` |
| `step` | int | — | Default 1, phải > 0 |
| `historyEnabled` | bool | — | Default `false` |
| `description` | string | — | Max 500 ký tự |

**Response 200:** `BaseResponse<NumberingTemplateDto>`

```json
{
  "code": "Sample:97500",
  "data": {
    "id": "a1b2c3d4-...",
    "key": "INVOICE",
    "format": "HD-{YYYY}-{SEQ:5}",
    "resetCycle": "yearly",
    "step": 1,
    "historyEnabled": true,
    "description": "Mã hoá đơn bán hàng",
    "isActive": true,
    "createdAt": "2026-12-05T10:00:00Z"
  }
}
```

**Errors:** `97502` (trùng key), `97504` (format thiếu SEQ), `97511` (step ≤ 0)

---

#### `GET /api/v1/numbering/templates` — Danh sách mẫu số

**FR:** NUM-FR-002 · **Permission:** `Numbering.Template.View`

**Query params:**

| Param | Type | Default | Mô tả |
|-------|------|---------|-------|
| `page` | int | 1 | Trang (1-based) |
| `size` | int | 10 | Kích thước trang |
| `search` | string | — | Tìm theo key hoặc description |
| `isActive` | bool | — | Lọc theo trạng thái |

**Response 200:** `BaseResponse<PagedResult<NumberingTemplateDto>>`

```json
{
  "code": "...",
  "data": {
    "items": [ { "id": "...", "key": "INVOICE", ... } ],
    "totalCount": 3,
    "page": 1,
    "size": 10
  }
}
```

---

#### `GET /api/v1/numbering/templates/{id}` — Chi tiết mẫu số

**FR:** NUM-FR-003 · **Permission:** `Numbering.Template.View`

**Response 200:** `BaseResponse<NumberingTemplateDetailDto>`

```json
{
  "code": "...",
  "data": {
    "id": "a1b2c3d4-...",
    "key": "INVOICE",
    "format": "HD-{YYYY}-{SEQ:5}",
    "resetCycle": "yearly",
    "step": 1,
    "historyEnabled": true,
    "description": "Mã hoá đơn bán hàng",
    "isActive": true,
    "createdAt": "2026-12-05T10:00:00Z",
    "sequences": [
      {
        "id": "seq-1",
        "periodKey": "2026",
        "partitionKey": "",
        "counter": 42,
        "state": { "lastInvoiceDate": "2026-12-05" },
        "lastGeneratedAt": "2026-12-05T10:30:00Z"
      },
      {
        "id": "seq-2",
        "periodKey": "2026",
        "partitionKey": "HN",
        "counter": 18,
        "state": {},
        "lastGeneratedAt": "2026-12-04T09:15:00Z"
      }
    ]
  }
}
```

**Errors:** `97501` (not found)

---

#### `PUT /api/v1/numbering/templates/{id}` — Sửa mẫu số

**FR:** NUM-FR-004 · **Permission:** `Numbering.Template.Manage`

**Request body:**

```json
{
  "format": "INV-{YYYY}-{SEQ:4}",
  "resetCycle": "monthly",
  "step": 1,
  "historyEnabled": true,
  "description": "Mã hoá đơn — format mới"
}
```

| Field | Type | Required | Ghi chú |
|-------|------|----------|---------|
| `format` | string | — | Phải chứa `{SEQ}` |
| `resetCycle` | enum | — | |
| `step` | int | — | Phải > 0 |
| `historyEnabled` | bool | — | |
| `description` | string | — | |

**Key không cho sửa** — đổi key = tạo mẫu mới. Sửa chỉ áp dụng cho số cấp sau (NUM-BR-005).

**Response 200:** `BaseResponse<NumberingTemplateDto>` (template sau khi sửa)

**Errors:** `97501`, `97504`, `97511`

---

#### `PATCH /api/v1/numbering/templates/{id}/toggle` — Vô hiệu hoá / Kích hoạt

**FR:** NUM-FR-005 · **Permission:** `Numbering.Template.Manage`

Không có body — toggle `IsActive`.

**Response 200:** `BaseResponse<NumberingTemplateDto>`

**Errors:** `97501`

---

### 3.2 Core — Cấp số + Counter

---

#### `POST /api/v1/numbering/next` — Cấp số mới

**FR:** NUM-FR-101..105 · **Permission:** caller's business permission (vd. `Invoice.Create`)

**Request body:**

```json
{
  "templateKey": "INVOICE",
  "partition": "HN",
  "context": {
    "UNIT": "HN",
    "invoiceDate": "2026-12-05",
    "invoiceId": "d4f7a2b1-...",
    "createdBy": "user-9c3e-..."
  }
}
```

| Field | Type | Required | Mô tả |
|-------|------|----------|-------|
| `templateKey` | string | ✔ | Khoá mẫu số |
| `partition` | string | — | Mã đơn vị tách dãy. Trống = dãy chung |
| `context` | object | — | Key-value tự do — dùng cho placeholder, guard, và history |

**Response 200:** `BaseResponse<NumberingResultDto>`

```json
{
  "code": "...",
  "data": {
    "counter": 43,
    "formattedValue": "HD-HN-2026-00043",
    "periodKey": "2026",
    "partition": "HN"
  }
}
```

**Errors:** `97501` (mẫu không tồn tại), `97503` (mẫu vô hiệu hoá), `97505` (thiếu placeholder), `97506` (guard failed — `error.message` chứa lý do cụ thể)

**Guard failed example:**

```json
{
  "code": "Sample:97506",
  "error": {
    "message": "Ngày hoá đơn phải sau 2026-12-05"
  }
}
```

---

#### `PUT /api/v1/numbering/counter` — Đặt lại counter

**FR:** NUM-FR-007 · **Permission:** `Numbering.Counter.Manage`

**Request body:**

```json
{
  "templateKey": "INVOICE",
  "periodKey": "2026",
  "partition": "HN",
  "value": 500,
  "force": false
}
```

| Field | Type | Required | Mô tả |
|-------|------|----------|-------|
| `templateKey` | string | ✔ | Khoá mẫu số |
| `periodKey` | string | — | Period cụ thể. Trống = period mặc định |
| `partition` | string | — | Mã đơn vị. Trống = dãy chung |
| `value` | long | ✔ | Giá trị mới |
| `force` | bool | — | Default `false`. `true` = cho phép value < counter hiện tại |

**Response 200:** `BaseResponse` (không có data)

**Errors:** `97501`, `97507` (value < counter hiện tại mà force = false), `97508` (chuỗi không tồn tại)

---

#### `GET /api/v1/numbering/counter` — Counter hiện tại

**FR:** NUM-FR-006 · **Permission:** `Numbering.Template.View`

**Query params:**

| Param | Type | Required |
|-------|------|----------|
| `templateKey` | string | ✔ |
| `periodKey` | string | — |
| `partition` | string | — |

**Response 200:** `BaseResponse<CounterDto>`

```json
{
  "code": "...",
  "data": {
    "counter": 42,
    "periodKey": "2026",
    "partition": "HN",
    "lastGeneratedAt": "2026-12-05T10:30:00Z"
  }
}
```

**Errors:** `97501`, `97508`

---

### 3.3 History — Lịch sử sinh số

---

#### `GET /api/v1/numbering/history` — Danh sách lịch sử

**FR:** NUM-FR-202 · **Permission:** `Numbering.History.View`

**Query params:**

| Param | Type | Default | Mô tả |
|-------|------|---------|-------|
| `templateId` | guid | ✔ | ID mẫu số |
| `page` | int | 1 | |
| `size` | int | 10 | |
| `status` | enum | `active` | `active` / `deleted` / `all` |
| `from` | date | — | Lọc từ ngày (GeneratedAt ≥) |
| `to` | date | — | Lọc đến ngày (GeneratedAt ≤ end of day) |

**Response 200:** `BaseResponse<PagedResult<NumberingHistoryDto>>`

```json
{
  "code": "...",
  "data": {
    "items": [
      {
        "id": 3,
        "counter": 42,
        "formattedValue": "HD-2026-00042",
        "periodKey": "2026",
        "partitionKey": "",
        "generatedAt": "2026-12-04T10:30:00Z",
        "contextJson": {
          "invoiceId": "inv-ccc",
          "createdBy": "user-01",
          "invoiceDate": "2026-12-04"
        },
        "isDeleted": false,
        "deletedAt": null
      }
    ],
    "totalCount": 5,
    "page": 1,
    "size": 10
  }
}
```

---

#### `GET /api/v1/numbering/history/search` — Tra cứu theo context

**FR:** NUM-FR-203 · **Permission:** `Numbering.History.View`

**Query params:**

| Param | Type | Required |
|-------|------|----------|
| `templateId` | guid | ✔ |
| `contextField` | string | ✔ |
| `contextValue` | string | ✔ |

**Response 200:** `BaseResponse<NumberingHistoryDto[]>`

Trả danh sách bản ghi khớp (không phân trang — kết quả thường ít). Chỉ trả row `IsDeleted = false`.

```json
{
  "code": "...",
  "data": [
    {
      "id": 3,
      "counter": 42,
      "formattedValue": "HD-2026-00042",
      "contextJson": { "invoiceId": "inv-ccc", "createdBy": "user-01" },
      ...
    }
  ]
}
```

---

#### `POST /api/v1/numbering/history/{id}/delete` — Xoá mềm

**FR:** NUM-FR-204 · **Permission:** `Numbering.History.Manage`

Không có body.

**Response 200:** `BaseResponse` (không có data)

**Errors:** `97509` (not found), `97510` (already deleted)

---

## 4. DTO Summary

| DTO | Dùng ở | Fields chính |
|-----|--------|-------------|
| `NumberingTemplateDto` | List, Create, Update, Toggle | id, key, format, resetCycle, step, historyEnabled, description, isActive, createdAt |
| `NumberingTemplateDetailDto` | GetById | Extends TemplateDto + `sequences: SequenceDto[]` |
| `NumberingSequenceDto` | Nested in Detail | id, periodKey, partitionKey, counter, state, lastGeneratedAt |
| `NumberingResultDto` | Next response | counter, formattedValue, periodKey, partition |
| `CounterDto` | GetCurrent | counter, periodKey, partition, lastGeneratedAt |
| `NumberingHistoryDto` | History list/search | id, counter, formattedValue, periodKey, partitionKey, generatedAt, contextJson, isDeleted, deletedAt |

## 5. Permission keys

| Key | Mô tả | Dùng ở |
|-----|-------|--------|
| `Numbering.Template.View` | Xem danh sách, chi tiết mẫu số + counter | GET templates, GET counter |
| `Numbering.Template.Manage` | Tạo, sửa, vô hiệu hoá mẫu số | POST/PUT/PATCH templates |
| `Numbering.Counter.Manage` | Đặt lại counter | PUT counter |
| `Numbering.History.View` | Xem, tra cứu lịch sử | GET history, GET history/search |
| `Numbering.History.Manage` | Xoá mềm lịch sử | POST history/{id}/delete |

`POST /next` không dùng permission Numbering — quyền do module nghiệp vụ kiểm (vd. `Invoice.Create` → gọi Next).

## 6. Truy vết

| Endpoint | FR | AC |
|----------|----|----|
| POST /templates | NUM-FR-001 | NUM-AC-001, NUM-AC-002 |
| GET /templates | NUM-FR-002 | NUM-AC-003 |
| GET /templates/{id} | NUM-FR-003, NUM-FR-006 | NUM-AC-004, NUM-AC-009 |
| PUT /templates/{id} | NUM-FR-004 | NUM-AC-005, NUM-AC-006 |
| PATCH /templates/{id}/toggle | NUM-FR-005 | NUM-AC-007, NUM-AC-008 |
| POST /next | NUM-FR-101..105 | NUM-AC-101..115 |
| PUT /counter | NUM-FR-007 | NUM-AC-010, NUM-AC-011 |
| GET /counter | NUM-FR-006 | NUM-AC-009 |
| GET /history | NUM-FR-202 | NUM-AC-204, NUM-AC-205 |
| GET /history/search | NUM-FR-203 | NUM-AC-206, NUM-AC-207 |
| POST /history/{id}/delete | NUM-FR-204 | NUM-AC-208..210 |
