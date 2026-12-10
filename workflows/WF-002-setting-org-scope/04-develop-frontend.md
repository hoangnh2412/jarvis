# 04-develop-frontend — Develop frontend React cho module Setting 3 phạm vi

> **WF-002** · step `04-develop-frontend` · owner `frontend-developer`

## Files changed: 6

| # | File | Thay đổi |
|---|---|---|
| 1 | `modules/settings/frontend/src/features/settings/types/index.ts` | Thêm `inheritedFrom` vào `SettingFormItem`, thêm `orgId` + `readOnly` + `isAdmin` vào `SettingConnection` |
| 2 | `modules/settings/frontend/src/features/settings/services/api.ts` | `configureSettingConnection` nhận `orgId`/`readOnly`/`isAdmin`, `getSettingConnection` trả 3 field mới, `request()` gửi header `X-Org-Id` |
| 3 | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx` | `connectionReadOnly`/`connectionIsAdmin` từ connection; ẩn `FormActions` khi `readOnly`; `handleSave` guard `readOnly`; badge "Kế thừa từ…" trên `SettingFieldCard` |
| 4 | `Sample/clients/web/src/types/settings.ts` | Thêm `inheritedFrom` vào type local |
| 5 | `Sample/clients/web/src/services/settings.ts` | Map `inheritedFrom` / `InheritedFrom` trong `mapFormItem` |
| 6 | `Sample/clients/web/src/routing/ShellSettingPage.tsx` | `resolveSettingApiBase` 3 route (platform/tenant/org), prop `orgId`, truyền `orgId` vào `configureSettingConnection` |

## Tiêu chí hoàn thành

| # | Tiêu chí | Đạt | Bằng chứng |
|---|---|---|---|
| 1 | `SettingConnection` hỗ trợ `OrgId` | ✅ | `types/index.ts` có `orgId?: string` |
| 2 | `SettingPage` hiển thị giá trị kế thừa (AC-004) | ✅ | Badge "Kế thừa từ {inheritedFrom}" trên `SettingFieldCard` khi `!item.isPersisted` |
| 3 | API service gọi đúng endpoint theo phạm vi | ✅ | `resolveSettingApiBase` → platform: `/v1/platform/settings`, tenant: `/v1/settings`, org: `/v1/org/settings` |
| 4 | Form chỉ đọc: ẩn nút Lưu cho người thường (BR-007) | ✅ | `connectionReadOnly` → ẩn `<FormActions>`, guard `handleSave` |
| 5 | `tsc --noEmit` 0 error | ✅ | Kit: 0 error. Sample: 0 error |

## Bằng chứng

- [x] Kit `modules/settings/frontend/`: `tsc --noEmit` — 0 error
- [x] Sample `Sample/clients/web/`: `tsc -b --noEmit` — 0 error
- [x] 6 file sửa, trace SET-UC-005, SET-FR-001, SET-FR-002, SET-AC-001..005, SET-BR-007, SET-BR-015, SET-BR-016
