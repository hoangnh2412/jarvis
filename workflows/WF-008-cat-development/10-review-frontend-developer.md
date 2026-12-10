# 10 — Review frontend

## Bang chung

| Muc | Gia tri |
|-----|---------|
| Ngay review | 2026-12-05 |
| Reviewer | frontend-developer (agent) |
| Scope | `modules/catalog/frontend/` (new), `modules/orgstructure/frontend/` (rewired) |
| So file | 8 file (xem danh sach duoi) |
| Backend doi chieu | `CatalogController.cs`, `CatalogHttpModels.cs`, `EffectiveCatalogItem.cs`, `EffectiveCatalogGroup.cs`, `ICatalogWriter.cs` |

Files reviewed:

1. `modules/catalog/frontend/src/http.ts`
2. `modules/catalog/frontend/src/types/index.ts`
3. `modules/catalog/frontend/src/services/catalog.ts`
4. `modules/catalog/frontend/src/index.ts`
5. `modules/catalog/frontend/package.json`
6. `modules/catalog/frontend/tsconfig.json`
7. `modules/orgstructure/frontend/src/services/orgStructure.ts`
8. `modules/orgstructure/frontend/src/pages/UnitTypesManagerDialog.tsx`

## Findings

### F-01 — OverrideItemInput.name khai bao khac backend (nen sua)

**File:** `modules/catalog/frontend/src/types/index.ts:62`

Frontend khai bao `name: string` (bat buoc), backend `OverrideItemRequest.Name` la `string?` (nullable — cho phep override chi sortOrder hoac isActive ma khong doi ten).

Hien tai khong gay loi (gui name luon hop le), nhung han che kha nang override mot phan.

**De xuat:** doi thanh `name?: string | null` cho khop backend.

### F-02 — eslint-disable react-hooks/exhaustive-deps trong UnitTypesManagerDialog (ghi chu)

**File:** `modules/orgstructure/frontend/src/pages/UnitTypesManagerDialog.tsx:120-121`

`actionsFor` useCallback chi khai bao `[deleteMutation]` trong deps, bo qua `openEdit`. `openEdit` chi goi state setter (stable reference) nen khong gay bug thuc te. Eslint-disable la pattern pho bien cho truong hop nay.

Khong can sua ngay — ghi nhan de phien sau neu refactor dialog.

### Kiem tra chi tiet theo checklist

#### 1. Convention React/TS

| Diem kiem | Ket qua |
|-----------|---------|
| Naming (camelCase function, PascalCase type/component) | Dat |
| Khong `any` | Dat — toan bo dung generic `unknown` hoac type cu the |
| Null handling | Dat — `string \| null` cho nullable field, optional `?` cho input |
| `type` thay vi `interface` cho data shape | Dat |
| Import `type` rieng (verbatimModuleSyntax) | Dat |

#### 2. API calls — doi chieu CatalogController

| Frontend function | HTTP | URL | Backend method | Khop |
|---|---|---|---|---|
| `listGroups` | GET | `/api/v1/catalogs` | `ListGroups` | Yes |
| `createGroup` | POST | `/api/v1/catalogs` | `CreateGroup` | Yes |
| `updateGroup` | PUT | `/api/v1/catalogs/{code}` | `UpdateGroup` | Yes |
| `listItems` | GET | `/api/v1/catalogs/{groupCode}/items` | `ListItems` | Yes |
| `createItem` | POST | `/api/v1/catalogs/{groupCode}/items` | `CreateItem` | Yes |
| `updateItem` | PUT | `/api/v1/catalogs/{groupCode}/items/{code}` | `UpdateItem` | Yes |
| `deleteItem` | DELETE | `/api/v1/catalogs/{groupCode}/items/{code}` | `DeleteItem` | Yes |
| `overrideItem` | POST | `.../items/{code}/override` | `OverrideItem` | Yes |
| `revertOverride` | DELETE | `.../items/{code}/override` | `RevertOverride` | Yes |
| `hideItem` | POST | `.../items/{code}/hide` | `HideItem` | Yes |
| `deactivateItem` | POST | `.../items/{code}/deactivate` | `DeactivateItem` | Yes |

11/11 endpoint khop. `encodeURIComponent` dung cho path parameter. Array validation cho list response.

#### 3. Types — doi chieu backend contract

| Frontend type | Backend record/class | Khop |
|---|---|---|
| `EffectiveCatalogGroup` | `EffectiveCatalogGroup` (Contracts) | Yes — 7/7 field |
| `EffectiveCatalogItem` | `EffectiveCatalogItem` (Contracts) | Yes — 10/10 field |
| `CreateGroupInput` | `CreateGroupRequest` | Yes |
| `UpdateGroupInput` | `UpdateGroupRequest` | Yes |
| `CreateItemInput` | `CreateItemRequest` | Yes |
| `UpdateItemInput` | `UpdateItemRequest` | Yes |
| `OverrideItemInput` | `OverrideItemRequest` | Gan khop — xem F-01 |

#### 4. Barrel exports (index.ts)

- `catalogHttp`, `catalogRequest` tu `./http` — co
- 12 service function tu `./services/catalog` — co, du 11 endpoint + `catalogQueryKeys`
- 7 type tu `./types` — co, day du

Khong thieu export nao.

#### 5. OST rewire — deprecated markers

| Function / Type | Deprecated marker | Goi CAT API |
|---|---|---|
| `OrgUnitTypeCatalogItem` type | `@deprecated Use EffectiveCatalogItem from @platform/catalog` | — |
| `JobPositionCatalogItem` type | `@deprecated` | — |
| `JobGradeCatalogItem` type | `@deprecated` | — |
| `JobTitleCatalogItem` type | `@deprecated` | — |
| `listUnitTypes()` | `@deprecated Use listItems('UNIT_TYPE')` | `GET /api/v1/catalogs/UNIT_TYPE/items` |
| `createOrgUnitType()` | `@deprecated Use createItem('UNIT_TYPE', data)` | `POST /api/v1/catalogs/UNIT_TYPE/items` |
| `updateOrgUnitType()` | `@deprecated Use updateItem('UNIT_TYPE', code, data)` | `PUT /api/v1/catalogs/UNIT_TYPE/items/{code}` |
| `deleteOrgUnitType()` | `@deprecated Use deleteItem('UNIT_TYPE', code)` | `DELETE /api/v1/catalogs/UNIT_TYPE/items/{code}` |
| `listJobPositions()` | `@deprecated Use listItems('JOB_POSITION')` | `GET /api/v1/catalogs/JOB_POSITION/items` |
| `listJobGrades()` | `@deprecated Use listItems('JOB_GRADE')` | `GET /api/v1/catalogs/JOB_GRADE/items` |
| `listJobTitles()` | `@deprecated Use listItems('JOB_TITLE')` | `GET /api/v1/catalogs/JOB_TITLE/items` |

11/11 deprecated function/type co marker. Tat ca goi `CAT_API` (`/api/v1/catalogs`) thay vi endpoint OST cu. `orgHttp` dung thay `catalogHttp` la chap nhan duoc cho bridge pattern (ca hai unwrap Jarvis envelope, scope headers tu middleware).

#### 6. Broken imports

Khong co import bi hong:
- `@platform/core` -> `platformHttp` (http.ts) — resolve qua tsconfig paths
- `../http` -> `catalogHttp` (catalog.ts) — file ton tai
- `../types` -> tat ca type import (catalog.ts) — file ton tai
- `@tanstack/react-query`, `lucide-react` (UnitTypesManagerDialog.tsx) — peer dependency tu host
- `../services/orgStructure` (UnitTypesManagerDialog.tsx) — file ton tai, export dung

#### 7. Diem tot

- `catalogQueryKeys` cho react-query consumer — pattern chuan, giup invalidation va prefetch.
- `unwrapApiBody` xu ly ca truong hop response co va khong co Jarvis envelope.
- Tach `http.ts` rieng, service rieng — de test va mock.
- `tsconfig.json` strict, verbatimModuleSyntax, path alias day du.
- `package.json` exports field chuan cho ESM bundler.

## Verdict

**PASS**

Khong co loi gay hong (breaking). Hai finding deu o muc "nen sua" hoac "ghi chu", khong chan merge. Code dung convention, type khop backend, endpoint khop controller, deprecated marker day du, import khong bi hong.
