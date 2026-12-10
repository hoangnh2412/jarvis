# 02-plan-frontend — Breakdown kỹ thuật frontend React cho module Setting 3 phạm vi

> **WF-002** · step `02-plan-frontend` · owner `frontend-developer`
> Skill: `minipower-frontend-plan-react`

## Tổng quan gap

Code frontend hiện tại hỗ trợ **2 phạm vi** (Platform / Tenant) qua `SettingConnection.requiresTenant` (boolean) và một `apiBase` cố định do host truyền.

Tài liệu yêu cầu **3 phạm vi** (Platform / Tenant / Org) + hiển thị giá trị kế thừa + ẩn/hiện nút Lưu theo quyền.

### Điểm cần thay đổi theo FR / BR

| FR / BR | Gap | Ảnh hưởng |
|---|---|---|
| `SET-FR-001` | Người dùng Org có quyền xem danh sách nhóm → cần route tới `/api/v1/org/settings` | `api.ts`, `SettingConnection`, `ShellSettingPage` |
| `SET-FR-002` | Giá trị kế thừa (`InheritedFrom`) chưa hiển thị trên UI | `SettingFormItem` type, `SettingFieldCard`, `SettingPage` |
| `SET-BR-007` | Nút Lưu luôn hiện → cần ẩn cho người dùng thường với mục chỉ đọc, hiện cho admin | `SettingPage` (nút save), `SettingFieldCard` (disable control) |
| `SET-BR-015` | Mục chưa lưu ở phạm vi hiện tại → hiển thị giá trị kế thừa từ phạm vi trên | `SettingFormItem` type, `SettingFieldCard` (badge) |
| `SET-BR-016` | Quyền bao trùm tenant → Org: UI cần tôn trọng permission backend | `SettingConnection` (truyền scope), `ShellSettingPage` (route) |

---

## 1. Type — Mở rộng `SettingFormItem` và `SettingConnection`

### 1.1 Thêm `inheritedFrom` vào `SettingFormItem`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/types/index.ts` |
| **Thay đổi** | Thêm property `inheritedFrom?: string \| null` vào type `SettingFormItem`. Giá trị: `"Platform"` / `"Tenant"` / `null` (phạm vi hiện tại đã persist). Backend trả trường này từ `SettingFormItemModel.InheritedFrom` (backend plan 3.12). |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-004 |
| **Phức tạp** | **S** |

### 1.2 Thêm `orgId` vào `SettingConnection`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/types/index.ts` |
| **Thay đổi** | Thêm property `orgId?: string` vào type `SettingConnection`. Dùng để host truyền Org ID cho phạm vi Org. Khi có `orgId`, API service sẽ gửi header `X-Org-Id` trong mỗi request. |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-001, SET-FR-002 |
| **AC** | SET-AC-001, SET-AC-002 |
| **Phức tạp** | **S** |

### 1.3 Thêm `readOnly` vào `SettingConnection`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/types/index.ts` |
| **Thay đổi** | Thêm property `readOnly?: boolean` vào type `SettingConnection`. Host truyền `true` khi người dùng không có quyền Manage. `SettingPage` dùng flag này để ẩn nút Lưu và disable control ghi. |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-005 |
| **Phức tạp** | **S** |

---

## 2. API service — route theo phạm vi + header `X-Org-Id`

### 2.1 Cập nhật `configureSettingConnection` nhận `orgId` và `readOnly`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/services/api.ts` |
| **Thay đổi** | (a) `configureSettingConnection(patch)` lưu thêm `patch.orgId` và `patch.readOnly` vào `connectionPatch`. (b) `getSettingConnection()` trả về object có thêm 2 field. |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-001 |
| **AC** | SET-AC-001 |
| **Phức tạp** | **S** |

### 2.2 Hàm `request()` gửi header `X-Org-Id` khi có `orgId`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/services/api.ts` |
| **Thay đổi** | Trong hàm `request<T>()`, nếu `connection.orgId` có giá trị (chuỗi không rỗng), thêm header `X-Org-Id` vào request. Backend `OrgSettingController` đọc header này để xác định scope Org (backend plan 2.4 — `RealmSettingScope`). |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-001, SET-FR-002 |
| **AC** | SET-AC-001, SET-AC-002 |
| **Phức tạp** | **S** |

---

## 3. `SettingPage` — hiển thị kế thừa + ẩn nút Lưu

### 3.1 `SettingFieldCard` — badge "Kế thừa từ…"

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` — component `SettingFieldCard` |
| **Thay đổi** | (a) Nhận thêm prop `inheritedFrom?: string \| null`. (b) Khi `inheritedFrom` có giá trị (ví dụ `"Platform"`, `"Tenant"`), hiển thị badge nhỏ bên cạnh badge "Chỉ đọc" hiện có: `"Kế thừa từ {inheritedFrom}"` (màu `info`, ví dụ `bg-blue-50 text-blue-700`). (c) Badge chỉ hiển thị khi `!item.isPersisted` (phạm vi hiện tại chưa lưu giá trị riêng). |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-003, SET-AC-004 |
| **Phức tạp** | **S** |

### 3.2 `SettingPage` — truyền `inheritedFrom` xuống `SettingFieldCard`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` — phần render grid `form.items.map()` |
| **Thay đổi** | Truyền `inheritedFrom={item.inheritedFrom}` vào `<SettingFieldCard>` cho mỗi item. Data `inheritedFrom` đã có sẵn trong response `getSettingForm()` sau khi type (1.1) và backend (plan 3.4, 3.12) hoàn thành. |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-003, SET-AC-004 |
| **Phức tạp** | **S** |

### 3.3 `SettingPage` — ẩn nút Lưu khi `readOnly`

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` — phần `<FormActions>` trong accordion |
| **Thay đổi** | (a) Đọc `getSettingConnection().readOnly` trong component (hoặc nhận qua state). (b) Khi `readOnly === true`: ẩn toàn bộ `<FormActions>` (nút Lưu) ở footer mỗi accordion. (c) Khi `readOnly === true`: truyền `disabled` cho mọi control ghi (input, toggle, select) trong `SettingControl`. (d) Hàm `handleSave` return sớm nếu `readOnly`. |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-005 |
| **Phức tạp** | **M** — cần truyền flag xuyên qua `SettingFieldCard` → `SettingControl`, và cân nhắc tương tác: control `isReadOnly` (backend) khác `readOnly` (quyền session). |

### 3.4 `handleSave` — lọc bỏ mục có `isReadOnly` ngoại trừ admin

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` — hàm `handleSave` |
| **Thay đổi** | Hiện tại `handleSave` đã filter `!item.isReadOnly` khi tạo payload (dòng 220–228). Logic này giữ nguyên — backend chịu trách nhiệm kiểm isAdmin bypass (backend plan 3.7). Frontend không cần biết isAdmin; chỉ cần đảm bảo khi `readOnly` connection thì không gọi API save. |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-005 |
| **Phức tạp** | **S** — chỉ thêm guard `readOnly`, logic filter item giữ nguyên. |

---

## 4. Sample — cập nhật host wrapper

### 4.1 `ShellSettingPage` — thêm route Org + truyền `orgId`

| Mục | Chi tiết |
|---|---|
| **File** | `Sample/clients/web/src/routing/ShellSettingPage.tsx` |
| **Thay đổi** | (a) Hàm `configureShellSetting(shell)` hiện xử lý 2 case: `app` → `/v1/settings`, khác → `/v1/platform/settings`. Thêm case thứ 3: khi shell = `'app'` và context có `orgId` → `apiBase` trỏ `/v1/org/settings`, truyền `orgId` vào `configureSettingConnection`. (b) Nhận `orgId` từ prop hoặc từ context hiện hành (vd. `getLoginOrgId()` hoặc `useOrgScope()`). (c) Truyền `readOnly` dựa trên quyền của session: nếu không có `Org.Setting.Manage` và `Tenant.Setting.Manage` → `readOnly: true`. |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-001, SET-FR-002 |
| **AC** | SET-AC-001, SET-AC-002, SET-AC-005 |
| **Phức tạp** | **M** — cần phối hợp logic chọn `apiBase` theo `shell` + `orgId`, và xác định quyền từ session. |

### 4.2 Sample `SettingPage` — thêm `inheritedFrom` vào type local

| Mục | Chi tiết |
|---|---|
| **File** | `Sample/clients/web/src/types/settings.ts` |
| **Thay đổi** | Thêm property `inheritedFrom?: string \| null` vào type `SettingFormItem` local của Sample. `mapFormItem` trong `Sample/clients/web/src/services/settings.ts` cũng cần map field `inheritedFrom` / `InheritedFrom` từ response. |
| **UC** | SET-UC-001, SET-UC-002, SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-004 |
| **Phức tạp** | **S** |

### 4.3 Sample `SettingPage` — hiển thị badge kế thừa + readOnly

| Mục | Chi tiết |
|---|---|
| **File** | `Sample/clients/web/src/pages/SettingPage.tsx` |
| **Thay đổi** | (a) Component `SettingFieldCard` local: thêm badge "Kế thừa từ…" tương tự kit (3.1). (b) Dùng `useReadOnlySession('app')` hiện có + logic quyền Org để ẩn nút Lưu. Sample `SettingPage` đã có `sessionReadOnly` flag — mở rộng logic cho trường hợp Org chỉ xem. |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-002 |
| **AC** | SET-AC-004, SET-AC-005 |
| **Phức tạp** | **M** — cần mirror thay đổi từ kit và phối hợp logic `sessionReadOnly` + quyền Org. |

### 4.4 Sample route — thêm entry cho Setting Org

| Mục | Chi tiết |
|---|---|
| **File** | `Sample/clients/web/src/routing/sampleShellRoutes.tsx` (hoặc file route tương đương) |
| **Thay đổi** | Thêm route element cho setting ở scope Org: render `<ShellSettingPage shell="app" />` với context Org. Nếu Org đã chọn trong session → tự truyền `orgId`. |
| **UC** | SET-UC-005 |
| **FR** | SET-FR-001 |
| **AC** | SET-AC-001 |
| **Phức tạp** | **S** |

---

## 5. Barrel export — cập nhật public API

### 5.1 Export type mới qua barrel

| Mục | Chi tiết |
|---|---|
| **File** | `modules/settings/frontend/src/features/settings/index.ts` |
| **Thay đổi** | Không cần thêm export mới — `SettingFormItem` và `SettingConnection` đã export. Field mới (`inheritedFrom`, `orgId`, `readOnly`) tự có sau khi sửa type (1.1, 1.2, 1.3). Chỉ cần verify barrel không bị break sau khi thêm field. |
| **FR** | — |
| **AC** | — |
| **Phức tạp** | **S** — verify only. |

---

## Tổng hợp theo FR

| FR | Mô tả | Dòng breakdown | Phức tạp tổng |
|---|---|---|---|
| **SET-FR-001** | Xem danh sách nhóm (Org có quyền) | 1.2 (orgId type), 2.1–2.2 (API route + header), 4.1 (ShellSettingPage), 4.4 (route) | **M** |
| **SET-FR-002** | Xem form — giá trị kế thừa + readOnly | 1.1 (inheritedFrom type), 1.3 (readOnly), 3.1–3.4 (SettingPage badge + ẩn Lưu), 4.1–4.3 (Sample) | **L** |

## Tổng hợp theo file

| # | File | Thay đổi | Dòng | Phức tạp |
|---|---|---|---|---|
| 1 | `modules/settings/frontend/src/features/settings/types/index.ts` | Thêm `inheritedFrom` vào `SettingFormItem`, thêm `orgId` và `readOnly` vào `SettingConnection` | 1.1, 1.2, 1.3 | S |
| 2 | `modules/settings/frontend/src/features/settings/services/api.ts` | `configureSettingConnection` nhận `orgId`/`readOnly`, `request()` gửi header `X-Org-Id` | 2.1, 2.2 | S |
| 3 | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` | `SettingFieldCard` badge kế thừa, `SettingPage` ẩn nút Lưu khi `readOnly`, guard `handleSave` | 3.1, 3.2, 3.3, 3.4 | M |
| 4 | `Sample/clients/web/src/routing/ShellSettingPage.tsx` | Thêm logic Org route + truyền `orgId`/`readOnly` | 4.1 | M |
| 5 | `Sample/clients/web/src/types/settings.ts` | Thêm `inheritedFrom` vào type local | 4.2 | S |
| 6 | `Sample/clients/web/src/pages/SettingPage.tsx` | Badge kế thừa + readOnly cho Sample | 4.3 | M |
| 7 | `Sample/clients/web/src/services/settings.ts` | Map `inheritedFrom` trong `mapFormItem` | 4.2 | S |
| 8 | `Sample/clients/web/src/routing/sampleShellRoutes.tsx` | Route entry cho Setting scope Org | 4.4 | S |
| 9 | `modules/settings/frontend/src/features/settings/index.ts` | Verify barrel export | 5.1 | S |

## Phụ thuộc backend (từ bước 01-plan-backend)

Các thay đổi frontend **chỉ hoạt động đầy đủ** sau khi backend hoàn thành:

| Backend item | Frontend cần |
|---|---|
| `OrgSettingController` route `/api/v1/org/settings` (plan 5.2) | API service gọi đúng endpoint (2.2) |
| `SettingFormItemModel.InheritedFrom` (plan 3.12) | Badge kế thừa (3.1) |
| `RealmSettingScope` đọc `X-Org-Id` header (plan 2.4) | Header `X-Org-Id` (2.2) |
| `OrgSettingPermissions` (plan 4.2) | `readOnly` flag từ quyền (4.1) |

> Trước khi backend xong, frontend có thể mock `InheritedFrom` trong response và test badge + readOnly với dữ liệu giả.

---

## Bằng chứng

- [x] Danh sách feature/page/component cần thêm hoặc sửa: 13 dòng, >= 1 dòng mỗi FR (SET-FR-001, SET-FR-002)
- [x] Mỗi dòng gắn trace SET-UC-*/SET-FR-*/SET-AC-*
- [x] Gắn độ phức tạp S/M/L cho mỗi dòng
