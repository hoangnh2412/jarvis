# ADR — Module Danh mục dùng chung (Platform.Catalog)

> **Trạng thái:** 🟢 **Accepted** (2026-12-04).
> **Ngày:** 2026-12-04
> **Loại:** Business module / Module Atomic (Library + Contracts + Persistence + Api)
> **Liên quan:** [DEC-REQ-009](../../../memory/decision-log.md) (tách danh mục từ OST, 2026-12-01), [ADR Orgs](./2026-10-17_platform_orgs-module.md), [ADR OrgStructure](./2026-10-17_platform_orgstructure-module.md), [ADR realm-scope-lock](./2026-11-19_platform_realm-scope-lock.md)
> **Phạm vi:** Catalog **danh mục dùng chung** — nhóm (CatalogGroup) và mục (CatalogItem), 3 tầng scope (System / Tenant / Org), override bằng shadow, phân cấp cha-con, seed mặc định. Consumer (OST, và các module tương lai) gọi qua Contracts (in-process). **Không** chứa cài đặt (module SET), **không** chứa phân quyền (Authorization seed), **không** chứa cơ cấu tổ chức (module OST — OST là consumer).
> **Ngoài phạm vi:** CRUD Tenant/Org (ADR riêng), cơ cấu tổ chức (ADR OrgStructure), Authorization engine, Setting module, UI production.
> **Nguyên tắc chung:** Không cần backward-compatible. Code hiện tại sửa theo logic mới đã chốt, dữ liệu cũ có thể xoá hết để seed lại.

---

## 1. Bối cảnh

### 1.1 Mô hình phân cấp

```text
Root
  └── Tenant (có thể có Tenant con — nhưng CAT không kế thừa giữa tenant cha-con)
        └── Org
              └── OrgStructure (consumer của CAT)
```

### 1.2 Hiện trạng trước ADR

Code hiện tại quản lý danh mục nghề nghiệp bên trong module OST bằng **4 bảng riêng**, mỗi bảng có entity interface và service riêng:

| Bảng | Interface | Service | Dữ liệu |
|------|-----------|---------|---------|
| `JobTitle` | `IJobTitleEntity` | `JobTitleCatalogService` | Chức danh: Kỹ sư, Kế toán viên… |
| `JobGrade` | `IOrgNamedCatalogEntity` | `JobGradeService` | Ngạch: G1, G2, G3… |
| `JobPosition` | `IOrgNamedCatalogEntity` | `JobPositionService` | Chức vụ: TGĐ, GĐ, Trưởng phòng… |
| `OrgUnitType` | `IOrgUnitTypeEntity` | `OrgUnitTypeService` | Loại đơn vị: Phòng, Ban, Nhóm… |

Seed hiện tại: `OrgStructureCatalogOptions` seed **per-Org, on-first-access** (lazy) — Org mới gọi API lần đầu → check trống → seed default.

### 1.3 DEC-REQ-009 (2026-12-01)

Tách danh mục dùng chung ra module `catalog` (`CAT`). Lý do:
- HR/Payroll muốn reference danh mục nghề nghiệp mà phải phụ thuộc OST — coupling sai.
- Người dùng yêu cầu danh mục dùng chung cho toàn hệ thống, không chỉ job.
- Thêm Bậc (`JOB_STEP`) thuộc Ngạch, thêm mô hình 3 tầng scope, bỏ `OrgChartPosition`.

---

## 2. Vấn đề

| # | Vấn đề | Hệ quả |
|---|--------|--------|
| P1 | Danh mục rải rác trong OST — 4 bảng riêng, 4 interface, 4 service | Module khác muốn dùng danh mục phải reference OST; thêm loại danh mục = thêm migration + code |
| P2 | Không có scope System/Tenant/Org | Không phân biệt danh mục mặc định hệ thống vs danh mục riêng tenant/org |
| P3 | Không có override | Org muốn tuỳ chỉnh tên/ẩn item phải đổi data chung, ảnh hưởng mọi org |
| P4 | Hierarchy cứng, pattern khác nhau | JobPosition có cha-con, JobGrade không có; OrgUnitType có Icon, JobTitle không có — mỗi bảng pattern riêng |
| P5 | Seed per-Org lazy | Race condition 2 request đồng thời; seed logic nằm trong runtime code, khó audit |

---

## 3. Quyết định

### 3.1 Mô hình dữ liệu (D1–D5)

#### D1 — Bảng chung hay bảng riêng

**Bối cảnh.** Code hiện tại dùng 4 bảng riêng. Mỗi entity có interface riêng (`IJobTitleEntity` với `OrgId`, `Code`, `Name`; `IOrgNamedCatalogEntity` thêm `SortOrder`; `IOrgUnitTypeEntity` thêm `Icon`). Service tương ứng: `JobTitleCatalogService`, `JobGradeService`, `JobPositionService`, `OrgUnitTypeService` — tất cả kế thừa `OrgNamedCatalogService<TEntity>`.

**Options.**

**(a) Giữ bảng riêng** — mỗi loại danh mục 1 bảng:

```
job_title (Id, OrgId, Code, Name)
job_grade (Id, OrgId, Code, Name, SortOrder)
job_position (Id, OrgId, Code, Name, SortOrder)
org_unit_type (Id, OrgId, Code, Name, SortOrder, Icon)
```

- Ưu: entity typed, FK typed, mỗi bảng có column riêng (Icon chỉ ở UnitType).
- Nhược: N loại = N bảng + N interface + N service. Thêm loại mới (VD: "Hình thức kỷ luật" cho HR) = thêm entity class + migration schema + DI registration + controller endpoint.

**(b) 2 bảng chung** `CatalogGroup` + `CatalogItem`:

```
catalog_group (Id, Code, Name, ...)
catalog_item  (Id, GroupCode, Code, Name, SortOrder, ...)
```

- Ưu: thêm loại danh mục = thêm data (insert row vào `catalog_group`), không thêm code hay migration schema. Mọi consumer dùng chung interface `ICatalogReader`.
- Nhược: mất type safety per-entity. Column đặc thù (Icon) phải tách ra ngoài (xem D5).

**Quyết định: (b) 2 bảng chung.** CAT là module dùng chung — consumer không cần biết shape entity cụ thể. Thêm group mới chỉ cần insert data, không cần migration schema.

---

#### D2 — Khoá tham chiếu: Id hay Code, FK hay không

**Bối cảnh.** Consumer (OST member) hiện lưu FK Guid: `JobPositionId`, `JobGradeId`, `JobTitleId`. Chuyển sang CAT chung → consumer lưu `CatalogItemId`. Câu hỏi: có tạo FK constraint không?

**Options.**

**(a) Guid Id + FK constraint** — consumer lưu `CatalogItemId REFERENCES catalog_item(Id)`:

- Ưu: DB enforce referential integrity, cascade delete.
- Nhược: CAT và consumer phải cùng schema/DB. Migration coupling: đổi CatalogItem schema → consumer migration gãy.

**(b) Guid Id, không FK** — consumer lưu Guid nhưng DB không có `FOREIGN KEY`:

- Ưu: deploy module độc lập, không gãy migration cross-module. Consumer ở DB khác vẫn reference được.
- Nhược: app phải tự check orphan reference.

**(c) String Code** — consumer lưu code string thay vì Guid:

- Ưu: human-readable, seed-friendly, dễ debug.
- Nhược: code đổi → reference gãy. String index chậm hơn Guid. Trùng code cross-group phải xử lý.

**Quyết định: (b) Guid Id, không FK.** Module deploy độc lập; kết hợp S1 (item đã reference → không xoá) → item không bao giờ mất khỏi DB → orphan risk thấp.

---

#### D3 — Unique key

**Bối cảnh.** Group và Item đều có scope (System / Tenant / Org). Cùng code có thể xuất hiện ở scope khác nhau (override/shadow).

**Ví dụ.**

```
Group JOB_TITLE:
  (Code=JOB_TITLE, TenantId=null,  OrgId=null)  → System scope
  (Code=JOB_TITLE, TenantId=T,     OrgId=null)  → Tenant T shadow (đổi name/metadata)

Item KS (Kỹ sư) trong group JOB_TITLE:
  (GroupCode=JOB_TITLE, Code=KS, TenantId=null, OrgId=null) → System scope
  (GroupCode=JOB_TITLE, Code=KS, TenantId=T,    OrgId=A)    → Org A override (đổi tên "Kỹ sư phần mềm")

Cùng code trong group khác:
  (GroupCode=JOB_GRADE, Code=SENIOR, ...)  → OK, group khác
  (GroupCode=JOB_POSITION, Code=SENIOR, ...) → OK, group khác
```

**Quyết định:**

| Đối tượng | Unique key |
|-----------|-----------|
| Group | `(Code, TenantId, OrgId)` — partial index cho NULL |
| Item | `(GroupCode, Code, TenantId, OrgId)` |

PostgreSQL: cần partial unique index hoặc `COALESCE` vì NULL trong unique constraint không so sánh bằng. Khuyên dùng 3 partial index (1 cho mỗi scope level).

---

#### D4 — Metadata JSON

**Bối cảnh.** Mỗi group có thể cần dữ liệu mở rộng (phân loại, tag…). Đa số là dữ liệu phân loại, không dùng cho nghiệp vụ hay chức năng cụ thể.

**Options.**

**(a) CAT validate metadata theo schema** — CAT biết cấu trúc JSON mỗi group:

- Nhược: coupling. CAT phải update mỗi khi consumer đổi schema metadata.

**(b) CAT lưu JSONB không validate, module cấu hình (SET) giữ schema definition** — consumer tự parse:

- Ưu: CAT đơn giản. SET đã có cơ chế khai báo nhóm/mục cài đặt, mở rộng thêm "khai báo metadata schema cho catalog group" tự nhiên.

**Quyết định: (b) CAT lưu JSONB, SET khai báo schema.** Module SET giữ definition, CAT không validate. Consumer tự parse metadata.

---

#### D5 — Extension field (Icon, Color, Description…)

**Bối cảnh.** `OrgUnitType` hiện có column `Icon` riêng với `AllowedIcons` validate danh sách cho phép. Đây là nghiệp vụ cụ thể (UI hiển thị icon cây đơn vị), không phải phân loại chung.

**Options.**

**(a) Column cố định trên CatalogItem** — thêm Icon, Color, Description vào bảng chung:

- Nhược: mọi group đều có Icon dù không cần. Thêm field cho 1 consumer = đổi schema chung.

**(b) Nằm trong Metadata JSON:**

- Nhược: mất type safety, không index được, D4 nói metadata chỉ dùng phân loại.

**(c) Satellite table tại consumer module** — consumer sở hữu bảng extension riêng:

- Ưu: CAT không biết về extension. Consumer hoàn toàn sở hữu schema + validate.

**Hai trường hợp.**

- **TH1 — Category dùng riêng 1 module:** satellite table tại module đó.
  VD: `ost_unit_type_ext(CatalogItemId, Icon, Color)` do OST sở hữu.

- **TH2 — Category dùng chung nhiều module**, mỗi module cần field riêng: **mỗi module có satellite riêng**.

Ví dụ TH2 — group `JOB_POSITION` dùng bởi OST (cần `Icon`), HR (cần `MinSalary`), Workflow (cần `ApprovalLevel`):

```
CatalogItem (CAT sở hữu)
  ├── ost_position_ext  (OST sở hữu: Icon)
  ├── hr_position_ext   (HR sở hữu: MinSalary, MaxSalary)
  └── wf_position_ext   (WF sở hữu: ApprovalLevel)
```

Mỗi module chỉ JOIN satellite **của chính mình**, không cần biết satellite module khác.

**Quyết định: (c) Satellite table, mỗi module riêng.** Phù hợp ownership: Icon là nghiệp vụ OST, không phải nghiệp vụ CAT.

---

### 3.2 Scope & Override (S1–S5)

#### Hành trình thiết kế scope

Ban đầu thiết kế **shadow model cổ điển**: override = tạo CatalogItem mới cùng Code khác scope, consumer nhận shadow Id. Phát hiện 3 vấn đề:

1. **Hierarchy gãy:** shadow có Id mới (B01) → child TP vẫn trỏ parent Id cũ (A02) → effective list trả B01 thay A02 → TP mồ côi (parent A02 không còn trong list).
2. **Consumer FK gãy:** member trỏ shadow Id B01 → xoá shadow → orphan.
3. **Phức tạp merge query:** 3-way merge System + Tenant + Org, deduplicate by Code, resolve parent chain.

Xét **4 phương án thay thế:**

| PA | Mô tả | N1 Mặc định | N2 Tuỳ chỉnh tên | N3 Ẩn item | Hierarchy gãy? | FK stable? | System thêm → Org thấy? |
|-----|-------|:-----------:|:-----------------:|:----------:|:---------------:|:----------:|:------------------------:|
| PA1 Clone | Copy data khi tạo Org, Org sở hữu hoàn toàn | ✅ copy | ✅ sửa thẳng | ✅ xoá bản copy | ✅ | ✅ | ❌ phải sync |
| PA2 Phẳng | System read-only, Org thêm riêng, không override | ✅ | ❌ | ❌ | ✅ | ✅ | ✅ |
| PA3 Override nhỏ | Thêm bảng `CatalogItemOverride(IsHidden, DisplayName)` | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| SET config | Org tạo group riêng, SET trỏ sang | ✅ | ✅ | ✅ | ✅ | ❌ đổi group = orphan | ✅ nếu chưa custom |

**(e) Hướng SET config** — Org tạo group riêng hoàn toàn, module Setting trỏ consumer sang group riêng:

- Ưu: CAT cực kỳ đơn giản (chỉ CRUD, không merge). Tận dụng SET đã có kế thừa 3 tầng. Hierarchy không gãy (mọi item cùng group, cùng owner).
- Nhược: Đổi group = consumer FK orphan (member trỏ item group cũ, group mới có Id khác). Tuỳ chỉnh nhỏ (ẩn 1 item) = phải clone cả group. System thêm item → Org đang dùng group riêng không thấy.

Ví dụ orphan: Org A dùng System `JOB_POSITION`, member gắn `JobPositionId = A02` (GĐ). Org A tạo group riêng `MY_JOB_POS` → SET trỏ sang → dropdown lấy từ group mới. Nhưng A02 không tồn tại trong group mới → member mất chức vụ.

**(PA3b) Cải tiến PA3** — override nằm trong chính bảng `CatalogItem` (shadow row cùng Code khác scope), nhưng **consumer nhận Id bản gốc (System/Tenant)** → FK stable vĩnh viễn. Không cần bảng thêm. Mọi phức tạp merge gói gọn trong CAT Contracts:

- Ưu: 2 bảng duy nhất (không thêm bảng override). FK consumer luôn stable (Id gốc). System thêm item → Org thấy ngay. Hierarchy nguyên vẹn (parent trỏ Id gốc). Revert = xoá override row, FK không gãy.
- Nhược: Merge logic phức tạp bên trong CAT Contracts (resolve scope, resolve parent). Nhưng phức tạp này gói gọn 1 nơi, consumer không biết.

---

#### S1 — Override model: PA3b (shadow + Id gốc)

**Quy tắc.** Override = tạo shadow row trong `CatalogItem` cùng `(GroupCode, Code)`, khác `(TenantId, OrgId)`. Khi trả về cho consumer qua Contracts: **Id = item scope cao nhất** (gốc), **data (Name, SortOrder, Metadata, IsActive, IsHidden) = tầng gần nhất**.

**Ví dụ cụ thể — cây chức vụ `JOB_POSITION`.**

Trạng thái ban đầu (System seed):

```
catalog_item table:
┌──────┬──────┬──────────────┬────────┬──────┬──────────────────────┬─────────┐
│  Id  │ Code │  Name        │Tenant  │ Org  │ ParentInGroupItemId  │ Scope   │
├──────┼──────┼──────────────┼────────┼──────┼──────────────────────┼─────────┤
│ A01  │ TGD  │ TGĐ          │ null   │ null │ null                 │ System  │
│ A02  │ GD   │ Giám đốc     │ null   │ null │ A01                  │ System  │
│ A03  │ PGD  │ Phó GĐ       │ null   │ null │ A02                  │ System  │
│ A04  │ TP   │ Trưởng phòng │ null   │ null │ A02                  │ System  │
│ A05  │ PP   │ Phó phòng    │ null   │ null │ A04                  │ System  │
│ A06  │ NV   │ Nhân viên    │ null   │ null │ A04                  │ System  │
└──────┴──────┴──────────────┴────────┴──────┴──────────────────────┴─────────┘

Cây:
  TGĐ (A01)
  └── GĐ (A02)
      ├── PGĐ (A03)
      └── TP (A04)
          ├── PP (A05)
          └── NV (A06)
```

Consumer gọi `ListEffectiveItems("JOB_POSITION", tenantT, orgX)` — chưa ai override:

```json
[
  { "id": "A01", "code": "TGD", "name": "TGĐ",          "parentId": null },
  { "id": "A02", "code": "GD",  "name": "Giám đốc",     "parentId": "A01" },
  { "id": "A03", "code": "PGD", "name": "Phó GĐ",       "parentId": "A02" },
  { "id": "A04", "code": "TP",  "name": "Trưởng phòng", "parentId": "A02" },
  { "id": "A05", "code": "PP",  "name": "Phó phòng",    "parentId": "A04" },
  { "id": "A06", "code": "NV",  "name": "Nhân viên",    "parentId": "A04" }
]
```

**Org X override GĐ — đổi tên:**

```
Thêm row:
│ B01  │ GD   │ Giám đốc ĐH │ T1   │ X    │ (null — không đổi parent) │ Org X │
```

Merge logic trong CAT Contracts:

1. Code=GD → 2 rows: A02 (System), B01 (Org X) → Org X gần nhất → thắng.
2. B01 không lưu parent → lấy từ A02 gốc: `ParentInGroupItemId = A01`.
3. Trả: `{ id: A02, code: "GD", name: "Giám đốc ĐH", parentId: A01 }`.
   - `id = A02` ← System Id (gốc, stable).
   - `name = "Giám đốc ĐH"` ← Org override data.
   - `parentId = A01` ← từ item gốc (vì override không lưu parent).

Consumer member lưu `JobPositionId = A02` → **FK stable vĩnh viễn** bất kể override hay revert.

**Revert:** xoá row B01 → consumer nhận `{ id: A02, name: "Giám đốc" }`. FK A02 vẫn đúng.

**Item đã reference → không xoá** (kể cả soft-delete). Chỉ có thể vô hiệu hoá (`IsActive=false`) hoặc ẩn (`IsHidden=true`) qua override.

---

#### S2 — Quyền CRUD theo scope

| Hành động | System | Tenant | Org |
|-----------|:------:|:------:|:---:|
| Tạo Group mới | ✔ | ✔ | ✔ (group riêng Org) |
| Shadow Group scope cao hơn | ✘ (đã cao nhất) | ✔ | ✔ |
| Tạo Item mới | ✔ | ✔ | ✔ |
| Shadow Item scope cao hơn | ✘ | ✔ | ✔ |
| Xoá Item/Group scope cao hơn | ✘ | ✘ | ✘ |
| Xoá shadow chưa reference | ✔ | ✔ | ✔ |
| Xoá shadow đã reference | ✘ | ✘ | ✘ |

Lưu ý: "System không thể shadow scope cao hơn" vì System đã là scope cao nhất — hiển nhiên.

---

#### S3 — Query trả effective only

Consumer nhận flat list, **không biết override tồn tại**. Response rules:

| Item loại | Id trong response |
|-----------|-----------------|
| System/Tenant item, chưa ai override | Id chính nó |
| System/Tenant item, có override ở scope thấp | **Id bản gốc** (System/Tenant) |
| Item mới do Org/Tenant tạo (không có bản gốc) | Id chính nó |

---

#### S4 — Ẩn và vô hiệu hoá

Quy trình ẩn item System `PGD` (Phó GĐ) ở Org X:

1. Org X tạo override row: `(Code=PGD, TenantId=T, OrgId=X, IsHidden=true)`.
2. CAT Contracts query → PGD effective có `IsHidden=true` → loại khỏi kết quả.
3. Consumer Org X không thấy PGD trong dropdown.
4. Item PGD System (A03) không bị động, Org Y vẫn thấy.

Vô hiệu hoá tương tự: override row `IsActive=false`. Consumer tuỳ chọn hiển thị item inactive (VD: label "(đã vô hiệu)") hoặc lọc hẳn.

---

#### S5 — Tenant con không kế thừa tenant cha

**Bối cảnh.** BRD §3: Tenant có thể có tenant con (chi nhánh, đại lý).

```
Tenant "Công ty ABC" (cha)
  ├── Tenant "Chi nhánh HN" (con)
  └── Tenant "Chi nhánh SG" (con)
```

**Options.**

**(A) Tenant cha-con cùng scope — kế thừa:** query System → Tenant cha → Tenant con → Org. Linh hoạt nhưng scope resolution phức tạp — không còn 3 tầng mà N tầng nếu tenant lồng nhau.

**(B) Mỗi tenant scope riêng — không kế thừa:** query System → Tenant → Org. Đúng 3 tầng, đơn giản.

**(C) Tenant con chỉ thấy System + bản thân:** bỏ qua tầng tenant cha.

**Ví dụ.** Tenant "Công ty ABC" tạo chức vụ "Phó Tổng" (scope Tenant). Chi nhánh HN (tenant con) có thấy "Phó Tổng" không?

**Quyết định: (B) Không kế thừa.** Chi nhánh không nhìn thấy "Phó Tổng" ở công ty ABC. Scope resolution đúng 3 tầng:

```
Query cho Org A thuộc Tenant "Chi nhánh HN":
  System → Tenant "Chi nhánh HN" → Org A
  (không thấy item của Tenant "Công ty ABC" dù ABC là cha)
```

Nếu ABC muốn Chi nhánh HN có "Phó Tổng" → tạo ở scope System, hoặc admin HN tự tạo.

---

### 3.3 Phân cấp (H1–H5)

#### H1 — Kết hợp inter-group và intra-group

**Bối cảnh.** Hai mô hình cha-con:

- **Inter-group:** Group con trỏ group cha qua `ParentGroupCode`. Item nhóm con **bắt buộc** trỏ item nhóm cha qua `ParentItemId`. VD: Bậc thuộc Ngạch — mỗi bậc phải thuộc 1 ngạch.
- **Intra-group:** Item cha-con trong cùng group qua `ParentInGroupItemId`, tuỳ chọn. VD: Chức vụ TGĐ > GĐ > TP — phân cấp phục vụ ABAC.

**Options.**

**(a) Loại trừ:** mỗi group chọn 1 pattern. Group có `ParentGroupCode` → chỉ inter-group. Group không có `ParentGroupCode` → chỉ intra-group.

**(b) Kết hợp:** 1 group dùng cả hai đồng thời.

**Ví dụ kết hợp — group `JOB_STEP` (`ParentGroupCode = JOB_GRADE`):**

```
Group JOB_GRADE (không có parentGroupCode):
  G1 ─── G2 ─── G3           (intra-group: G3 > G2 > G1)
  │      │      │
Group JOB_STEP (parentGroupCode = JOB_GRADE):
  B1,B2  B3,B4  B5           (inter-group: mỗi bậc thuộc 1 ngạch)
                               (intra-group: B2 > B1 trong G1)
```

Mỗi CatalogItem có 2 field:

| Field | Ý nghĩa | Bắt buộc |
|-------|---------|----------|
| `ParentItemId` | Item ở **group cha** (inter-group) | Bắt buộc nếu Group có `ParentGroupCode` |
| `ParentInGroupItemId` | Item cha **cùng group** (intra-group) | Tuỳ chọn, mọi group đều dùng được |

**Quyết định: (b) Kết hợp.** CatalogItem có cả 2 field parent.

---

#### H2 — Inter-group chỉ 1 cấp

Group chain tối đa: `JOB_STEP` → `JOB_GRADE`. Không cho phép `JOB_GRADE` → `???`. Đủ cho use case hiện tại.

---

#### H3 — Intra-group không giới hạn độ sâu

Cây chức vụ: TGĐ → GĐ → PGĐ → TP → PP → NV → … không giới hạn. Cần materialized path hoặc CTE recursive cho query.

---

#### H4 — Chống vòng lặp

Validate ancestor chain khi write (tạo hoặc sửa parent). Đi ngược từ parent mới lên ancestor; nếu gặp lại chính item đang sửa → reject.

Tương tự logic `EnsureParentAsync` đã có trong `TenantManager.cs:180-209` (chống cycle tenant cha-con) và `OrgLockEvaluator.OrgChainLevelAsync` (đi ngược chuỗi org cha, `MaxDepth = 64`).

**Ví dụ — Org X override TGĐ, đổi parent = TP:**

```
System: TGĐ(A01) → GĐ(A02) → TP(A04)

Org X muốn override TGĐ, đặt parent = TP (A04):
  Validate: TP(A04).parent = GĐ(A02) → GĐ(A02).parent = TGĐ(A01) → TGĐ = item đang sửa
  → CYCLE DETECTED! → reject
```

---

#### H5 — Override lưu parent

**Bối cảnh.** Org X muốn chuyển TP từ con GĐ thành con TGĐ (ngang hàng GĐ):

```
System:         Org X muốn:
  TGĐ             TGĐ
  └── GĐ          ├── GĐ
      └── TP       └── TP   ← đưa lên ngang GĐ
```

**Options.**

**(a) Override không lưu parent** — parent luôn từ gốc:

- Ưu: merge logic đơn giản. Cây System bất biến.
- Nhược: Org muốn đổi cây phải: (1) ẩn TP System, (2) tạo item mới TP2 ở Org scope với parent = TGĐ, (3) migrate member từ TP → TP2.

Ví dụ — Org X override GĐ đổi tên nhưng **không** lưu parent:

```
Override B01 (Code=GD, Org X, Name="GĐ ĐH", ParentInGroupItemId=null)
  → merge: B01 không có parent → lấy từ gốc A02: parent = A01 (TGĐ)
  → TP(A04) parent = A02 (GĐ) → effective GĐ cũng id = A02 → cây đúng
  → Nhưng KHÔNG THỂ đổi parent TP sang TGĐ
```

**(b) Override lưu parent** — override có parent → dùng override, không có → lấy từ gốc:

- Ưu: Org đổi vị trí trong cây bằng 1 override row.
- Nhược: merge logic phức tạp hơn (check override có parent?).

Ví dụ — Org X override TP đổi parent:

```
Override B02 (Code=TP, Org X, ParentInGroupItemId=A01)
  → merge: B02 có parent = A01 (TGĐ) → dùng A01
  → Response: { id: A04, code: "TP", parentId: A01 }
  → Cây Org X: TGĐ ← TP (ngang hàng GĐ) ✅
```

**Quyết định: (b) Lưu parent.** Có nhu cầu thực đổi vị trí cây ở Org.

---

#### Parent reference: Id vs Code

**Bối cảnh.** `ParentItemId` và `ParentInGroupItemId` lưu bằng Guid Id hay string Code?

**Options.**

**(a) Code** — `ParentInGroupItemCode = "TGD"`:

- Ưu: đọc hiểu ngay trong DB/seed. Khi shadow thay thế item gốc, Code tự resolve effective item (cùng Code, scope gần nhất thắng).
- Nhược: resolve parent = tìm item by Code + GroupCode + scope resolution → nhiều bước. Trùng Code khác scope phải resolve priority. String index chậm hơn Guid.

**(b) Id** — `ParentInGroupItemId = A01`:

- Ưu: trỏ trực tiếp, 1 bước lookup. Guid index nhanh. Không cần resolve scope khi tìm parent. Nhất quán D2 (consumer cũng dùng Id).
- Nhược: seed data khó đọc (Guid thay vì tên).

**Ví dụ so sánh.**

```
Code: Override B02 (TP, Org X, ParentInGroupItemCode="TGD")
  → resolve "TGD" → tìm effective item code TGD ở scope Org X → A01
  → 2 bước: resolve code → resolve scope

Id:   Override B02 (TP, Org X, ParentInGroupItemId=A01)
  → A01 là System item → effective Id = A01
  → 1 bước: trỏ thẳng
```

**Quyết định: (b) Id.** PA3b đảm bảo consumer nhận System Id → parent trỏ thẳng System Id resolve đúng. Code giải quyết bài toán "hierarchy gãy khi shadow trả shadow Id" — nhưng PA3b đã loại bỏ bài toán đó (luôn trả Id gốc). Giờ Code không còn ưu điểm thiết kế, và Id tốt hơn ở: nhanh (Guid index), đơn giản (trỏ trực tiếp), nhất quán D2.

---

### 3.4 Consumer Contract (C1–C5)

#### C1 — Contracts in-process (DI)

Consumer inject interface (VD: `ICatalogReader`) từ package `Platform.Catalog.Contracts`. Không gọi REST API.

- Nhanh (in-process, cùng process monolith/modular monolith).
- API path `/api/v1/catalogs/...` vẫn cần cho **UI admin quản lý danh mục** — nhưng consumer backend không gọi API.

#### C2 — Deactivation check

**Bối cảnh.** Trước khi vô hiệu hoá/ẩn/xoá item, cần kiểm consumer có đang dùng không.

**Options.**

**(a) Callback interface `ICatalogUsageChecker`** — consumer đăng ký DI, CAT gọi tất cả trước khi thao tác:

- Ưu: đơn giản, in-process, đồng bộ. Consumer trả `true` (đang dùng → chặn) hoặc `false`. Mở rộng sau: consumer đăng ký callback → callback publish event đến nơi cần kiểm tra.
- Nhược: CAT phải resolve tất cả checker, gọi lần lượt. Thêm consumer = thêm DI registration.

**(b) Consumer tự check trước khi gọi API** — CAT không biết consumer nào đang dùng:

- Ưu: CAT không coupling với consumer.
- Nhược: consumer có thể quên check → item bị vô hiệu hoá trong khi đang dùng. Không enforce ở tầng CAT.

**(c) Domain event** — CAT publish `ItemDeactivating`, consumer subscribe và throw nếu không cho phép:

- Ưu: loose coupling. Consumer đăng ký lắng nghe.
- Nhược: phức tạp hơn callback (cần event bus). Khó trả lời đồng bộ "có cho phép không?" (event thường async).

**Quyết định: (a) Callback `ICatalogUsageChecker`.** Đơn giản, đồng bộ, enforce ở CAT. Mở rộng sau thành event nếu cần broadcast rộng hơn — callback nội bộ có thể publish event ra ngoài khi cần.

#### C3 — Code immutable, xoá bị chặn

- Code item không đổi sau khi tạo.
- Override đổi: Name, ParentItemId, ParentInGroupItemId, SortOrder, IsActive, IsHidden, Metadata.
- Xoá bị chặn nếu đã có consumer reference (kể cả soft-delete).

#### C4 — Consumer tạo group mới

- System: seed qua EF migration (M1).
- Tenant/Org: tạo runtime qua API.
- Consumer module muốn thêm group "Hình thức kỷ luật" → seed System qua migration hoặc Org admin tạo runtime.

#### C5 — isSystem vs user group

- `isSystem = true`: seed lúc deploy, **không xoá**, migration quản lý.
- `isSystem = false`: user tạo runtime, xoá nếu chưa reference.

---

### 3.5 Seed & Migration (M1–M4)

#### M1 — System seed qua EF migration

**Options.**

**(a) EF migration `InsertData`** — data có sẵn trước khi app nhận request:

- Ưu: deterministic, dễ audit (migration file trong git), không race condition.
- Nhược: migration phải chạy trước app start.

**(b) Lazy on-first-access** — code hiện tại OST:

- Ưu: không cần migration.
- Nhược: race condition 2 request đồng thời, seed logic trong runtime code khó audit, lần đầu chậm.

**(c) Startup cho System, lazy cho Org:**

- Ưu: System deterministic, Org seed đúng thời điểm.
- Nhược: hai cơ chế, phải maintain cả hai.

**Quyết định: (a) EF migration `InsertData`.** Nhất quán: Org/Tenant tạo group/item riêng = runtime, không phải seed → không cần lazy.

#### M2 — Seed versioning: additive migration

Mỗi deploy thêm item mới = migration mới với `InsertData`. Không sửa/xoá item đã có (chỉ thêm thiếu). EF migration đã hỗ trợ `InsertData` sinh migration mới.

#### M3 — Migration path: clean cut

Xoá 4 bảng cũ (`job_title`, `job_grade`, `job_position`, `org_unit_type`), tạo 2 bảng mới (`catalog_group`, `catalog_item`), seed data mới. Không backward-compatible, không dual-write, không mapping view.

#### M4 — UnitType migration

`OrgUnit.UnitType` hiện là `string` (code) → chuyển sang `CatalogItemId` (`Guid`), không FK vật lý (D2).

---

### 3.6 API & UI (A1–A4)

#### A1 — Controller chung

**Options.**

**(a) Controller chung** `/api/v1/catalogs/{groupCode}/items`:

- Ưu: 1 controller, RESTful, dễ maintain. Consumer frontend gọi 1 nơi.
- Nhược: GroupCode trong URL → frontend phải biết group code.

**(b) Consumer expose riêng** (VD: OST vẫn expose `/org-structure/unit-types`):

- Ưu: backward-compatible, URL ngữ nghĩa rõ.
- Nhược: N module = N controller duplicate.

**(c) Cả hai:**

- Nhược: hai nơi expose cùng data → confusing.

**Quyết định: (a) Controller chung.** Consumer satellite data expose API riêng chỉ cho extension (VD: OST expose `/api/v1/org-structure/unit-type-ext/{itemId}` cho Icon).

```
UI cần chức vụ:
  GET /api/v1/catalogs/JOB_POSITION/items    ← CAT API (data chính)

UI cần icon loại đơn vị:
  GET /api/v1/catalogs/UNIT_TYPE/items       ← CAT API (data chính)
  GET /api/v1/org-structure/unit-type-ext    ← OST API (satellite riêng)
```

#### A2 — Deprecate OST API cũ

Deprecate `/org-structure/unit-types`, `/org-structure/job-positions`, `/org-structure/job-grades`, `/org-structure/job-titles`. Chuyển sang `/catalogs/...`.

#### A3 — UI quản lý danh mục

Kết hợp theo vai trò:

| Vai trò | UI |
|---------|-----|
| Platform admin | Màn hình CAT chung — quản lý mọi group System |
| Tenant admin | Cùng màn hình CAT — lọc scope Tenant |
| Org admin | Cùng màn hình CAT — lọc scope Org, override |
| Consumer module | Dialog riêng **chỉ cho extension data** (VD: OST dialog cài Icon) |

#### A4 — Scope trong API request

TenantId/OrgId lấy từ token + header scope hiện tại (ADR realm-scope-lock). Request body không chứa scope — scope implicit từ authentication context. Platform admin quản lý System scope → không gửi TenantId/OrgId.

---

### 3.7 Hiệu năng (P1–P2)

#### P1 — Cache per-org, invalidate khi admin sửa

Cache key: `(groupCode, tenantId, orgId)`. Invalidation: khi admin CRUD catalog → clear cache key liên quan. Dùng `Platform.Caching` đã có (memory + Redis distributed, pub/sub invalidation).

#### P2 — Nhiều group × item, query thường xuyên

Danh mục là dữ liệu chính, rất hay query đến → **phải có cache**. Data ít đổi → cache-friendly, TTL dài.

---

### 3.8 Ranh giới (B1–B4)

#### B1 — CAT vs SET: tách hoàn toàn

| | CAT (Catalog) | SET (Setting) |
|---|---|---|
| Là gì | Danh mục nghiệp vụ: chức vụ, ngạch, loại đơn vị… | Danh mục cài đặt: Email.Host, Security.PasswordLength… |
| Ai tạo | Admin tạo runtime (UI) + System seed (migration) | Developer khai báo trong code (`ISettingDefinitionProvider`) |
| Lifecycle | User-managed (thêm/sửa/xoá item runtime) | Code-defined (key cố định, không tạo/xoá runtime) |
| Scope | System / Tenant / Org (override) | Platform / Tenant / Org (kế thừa giá trị) |

SET khai báo metadata schema cho CAT (D4). Nếu SET cũng dùng CatalogGroup → CAT biết về SET → vòng. Giữ tách.

#### B2 — CAT vs Authorization: tách hoàn toàn

Authorization có `AuthorizationSeedCatalog` riêng (seed Role + Policy). Cơ chế seed khác (Auth: code-based startup `AuthorizationSeeder.SeedAsync()`, CAT: EF migration `InsertData`). Bản chất data khác: CAT = nghiệp vụ user-managed, Auth = hạ tầng ít đổi.

#### B3 — CAT không kiểm lock

Middleware đã xử lý:

```
Request → MultiOrgMiddleware → IRequestScopeResolver.ResolveAsync()
  → ICatalogLockReader.GetAsync(tenantId, orgId)
    → OrgCatalogLockReader: đọc lock chain tenant + org
  → lock ≥ Write → RequestReadOnly.Mark(context)
  → ReadOnlyRequestFilter: chặn POST/PUT/PATCH/DELETE
```

CAT chỉ cần dùng đúng HTTP method (GET cho đọc, POST/PUT/DELETE cho ghi). Code tham chiếu: `MultiOrgMiddleware.cs:37-38`, `RequestReadOnly.cs`, `ReadOnlyRequestFilter.cs`.

#### B4 — Không circular dependency

```
IAM (auth/RBAC)
 ↑         ↑
ORG        │
 ↑         │
CAT ───────┘   (CAT dùng IAM cho RBAC, dùng ORG cho scope)
↑   ↑
OST  SET        (OST dùng CAT items, SET khai báo schema cho CAT metadata)
```

IAM không dùng CAT (permission catalog là code-defined riêng). ORG không dùng CAT. SET không phụ thuộc CAT ở mức code (chỉ khai báo schema → config data). Hướng dependency luôn đi lên.

---

### 3.9 Edge cases (E1–E5)

#### E1 — Cấm ẩn item có con

Phải ẩn từ lá lên. Ẩn GĐ mà TP đang là con → reject.

Ví dụ:

```
System: TGĐ → GĐ → TP, PGĐ

Org X muốn ẩn GĐ:
  Check effective tree: GĐ có con TP, PGĐ → reject "Không thể ẩn — có item con"
  Org X phải ẩn TP và PGĐ trước → rồi mới ẩn GĐ
```

#### E2 — Override ảnh hưởng đúng 1 item, con không tự theo

Ví dụ:

```
System:
  TGĐ (A01, parent=null)
  └── GĐ (A02, parent=A01)
      ├── TP (A04, parent=A02)
      └── PGĐ (A03, parent=A02)

Org X override GĐ, đổi parent = null (tách thành gốc riêng):
  Override B01 (Code=GD, Org X, ParentInGroupItemId=null)

Effective tree Org X:
  TGĐ (A01, parent=null)       ← System, không override
  GĐ  (A02, parent=null)       ← override đổi parent → gốc riêng
      ├── TP  (A04, parent=A02) ← System, parent vẫn trỏ GĐ (A02)
      └── PGĐ (A03, parent=A02)← System, parent vẫn trỏ GĐ (A02)

Kết quả cây:
  TGĐ              GĐ
  (không con)       ├── TP
                    └── PGĐ
```

TP, PGĐ **vẫn con GĐ** vì parent Id = A02, effective GĐ cũng Id = A02. Chỉ GĐ tách khỏi TGĐ. Org X muốn TP cũng tách → phải override TP riêng.

#### E3 — Validate cycle trên effective tree khi đổi parent

Ví dụ:

```
System: TGĐ(A01) → GĐ(A02) → TP(A04)

Org X muốn override TGĐ, đổi parent = TP:
  Validate: TP(A04).parent=GĐ(A02) → GĐ(A02).parent=TGĐ(A01) → TGĐ = item đang sửa
  → CYCLE DETECTED! → reject: "Không thể đặt TGĐ là con của TP vì tạo vòng lặp"
```

#### E4 — Override thắng System, Org không thấy System đổi

Ví dụ:

```
Ban đầu:
  System: GĐ (A02, Name="Giám đốc")
  Org X override: (B01, Name="Giám đốc ĐH")
  → Org X thấy: { id: A02, name: "Giám đốc ĐH" }
  → Org Y (không override) thấy: { id: A02, name: "Giám đốc" }

Platform admin đổi tên System: "Giám đốc" → "Giám đốc công ty"
  → Org X vẫn thấy: "Giám đốc ĐH" (override thắng)
  → Org Y thấy: "Giám đốc công ty" (System đổi)

Org X xoá override B01:
  → Org X thấy: "Giám đốc công ty" (System hiện tại — hiệu ứng delayed)
```

#### E5 — Nhiều Org override cùng item System: độc lập

```
System: GĐ (A02, Name="Giám đốc")
Org X override: (B01, Name="Giám đốc ĐH")
Org Y override: (C01, Name="Director")

Consumer Org X nhận: { id: A02, name: "Giám đốc ĐH" }
Consumer Org Y nhận: { id: A02, name: "Director" }
Consumer Org Z nhận: { id: A02, name: "Giám đốc" }

Ba Org cùng Id = A02, data khác nhau. Org X sửa/xoá override → chỉ ảnh hưởng Org X.
```

---

## 4. Hệ quả

### 4.1 Module mới

| Package | Trách nhiệm |
|---------|-------------|
| `Platform.Catalog` | Domain: entity interface, merge logic, validation |
| `Platform.Catalog.Contracts` | Consumer interface: `ICatalogReader`, `ICatalogWriter`, `ICatalogUsageChecker` |
| `Platform.Catalog.EntityFramework` | Persistence: DbContext mapping, EF repository, seed migration |
| `Platform.Catalog.Api` | HTTP API: controller `/api/v1/catalogs/...`, scope resolution |

### 4.2 Refactor cần thiết

| Việc | Module ảnh hưởng |
|------|-----------------|
| Xoá 4 entity cũ (`IJobTitleEntity`, `IOrgNamedCatalogEntity`, `IOrgUnitTypeEntity`, `IPositionEntity`) | OST, frameworks/Platform.Host |
| Xoá 4 service cũ, inject `ICatalogReader` | OST |
| Xoá 4 bảng cũ, tạo 2 bảng mới, seed data | EF migration |
| Deprecate OST API cũ, đổi frontend sang CAT API | OST frontend, Sample |
| `OrgUnit.UnitType` string → `CatalogItemId` Guid | OST entity, migration |

### 4.3 Doc-debt

- **#12:** UC/FR/AC/TC cho module CAT chưa viết.
- **#13:** Refactor code theo DEC-REQ-009 — cập nhật scope: bao gồm toàn bộ entity/service/migration/API/frontend.

---

## 5. Change log

| Ngày | Thay đổi |
|------|---------|
| 2026-12-04 | Khởi tạo. Chốt 30 bài toán (D1–D5, S1–S5, H1–H5, C1–C5, M1–M4, A1–A4, P1–P2, B1–B4) + 5 edge case (E1–E5). |
