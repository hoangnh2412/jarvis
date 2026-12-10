# 08-review-frontend — Review frontend Setting 3 phạm vi

> **WF-002** · step `08-review-frontend` · owner `frontend-developer`
> Skill: `minipower-review-frontend-developer-react`

## Phạm vi review

Code frontend thay đổi trong WF-002 bước 04 (develop) + 06 (autotest E2E).

## Góp ý

| # | Mức | Vị trí | Tiêu chí | Góp ý | Đề xuất |
|---|---|---|---|---|---|
| 1 | nên sửa | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx#handleSave:235` | SET-BR-007 | `handleSave` lọc `filter((item) => !item.isReadOnly)` — admin cũng bị lọc mục readOnly khỏi payload. Kit đã có `connectionIsAdmin` nhưng `handleSave` chưa dùng để include mục readOnly khi admin. | Đổi filter: `!item.isReadOnly \|\| connectionIsAdmin` để admin gửi được mục readOnly. |
| 2 | nên sửa | `Sample/clients/web/src/pages/SettingPage.tsx#SettingControl:419` | Nhất quán | `InputText` fallback dùng `disabled={item.isReadOnly}` cứng, không xét `readOnly` prop của component. Các control khác (Textarea, Combobox, Checkbox, Password) đều dùng `const disabled = item.isReadOnly \|\| readOnly`. | Đổi thành `disabled={item.isReadOnly \|\| readOnly}` cho nhất quán. |
| 3 | nên sửa | `Sample/clients/web/src/routing/ShellSettingPage.tsx#configureShellSetting` | SET-BR-007 | `ShellSettingPage` truyền `orgId` và `readOnly` (gián tiếp qua `configureSettingConnection`) nhưng **chưa truyền `isAdmin`**. Kit SettingPage đọc `isAdmin` từ connection — thiếu thì luôn `false` → admin không bypass được readOnly trên UI. | Thêm logic detect admin role (đọc từ JWT claims / auth context) rồi truyền `isAdmin: true` trong `configureShellSetting`. |
| 4 | ghi chú | `modules/settings/frontend/src/features/settings/pages/SettingPage.tsx#SettingFieldCard:457-461` | UX | Badge "Kế thừa từ..." chỉ hiện khi `item.inheritedFrom && !item.isPersisted`. Logic đúng: mục đã persist ở scope hiện tại thì không hiện badge. Rõ ràng. | Không cần sửa — ghi nhận logic đúng. |
| 5 | ghi chú | `autotest/sample/tests/api/org-settings.spec.ts` | SET-UC-005, SET-AC-004, SET-AC-016 | 3 spec đầy đủ: (1) xem nhóm, (2) xem form + lưu giá trị riêng Org, (3) kiểm tra kế thừa. Skip graceful khi không có mục sửa được / không có mục kế thừa. Pattern khớp các spec hiện có. | Không cần sửa. |
| 6 | ghi chú | `autotest/sample/integrations/sample/org-settings-api.client.ts` | Convention | `OrgSettingsApiClient` extend `ApiClient`, có cả `getX` (parse) và `getXRaw` (status/body). Khớp pattern `SettingsApiClient` hiện có. | Không cần sửa. |
| 7 | ghi chú | `modules/settings/Platform.Modules.Setting.API/Controllers/OrgSettingController.cs` | SET-BR-016 | Controller chưa có `[Authorize]` attribute (class-level hay method-level) — giống `SettingController` (tenant) trước khi sửa. Quyền bao trùm chưa enforce ở API. | Nằm ngoài scope frontend review — chuyển review backend (#7). |

## Tổng kết

- **phải sửa**: 0
- **nên sửa**: 3 (#1, #2, #3)
- **ghi chú**: 4 (#4, #5, #6, #7)

Góp ý #1 và #3 ảnh hưởng trực tiếp đến SET-BR-007 (admin bypass readOnly): UI hiện tại không hoàn toàn đúng spec vì admin chưa gửi được mục readOnly (#1) và chưa được detect là admin (#3). Tuy nhiên backend đã enforce đúng — đây là UX gap, không phải lỗi chức năng.

Góp ý #7 về `OrgSettingController` thiếu `[Authorize]` thuộc scope review backend.

## Bằng chứng

- [x] Review 11 file frontend (kit types, api, page; Sample types, services, page, routes; autotest client, registry, bootstrap, spec)
- [x] Bảng góp ý: 7 mục (0 phải sửa, 3 nên sửa, 4 ghi chú)
- [x] Kiểm TypeScript types: `inheritedFrom`, `orgId`, `readOnly`, `isAdmin` đúng kiểu
- [x] Kiểm API integration: `X-Org-Id` header gửi đúng, 3-route resolver đúng
- [x] Kiểm UX: badge kế thừa logic đúng, readOnly guard có nhưng thiếu isAdmin detection
- [x] Kiểm autotest: 3 spec cover UC-005 + AC-004 + AC-016, pattern khớp existing specs

---

## Vòng sửa 1 — FE-1..3

| Vòng | Góp ý | Task # | Lá | Cách xử lý | Kết quả |
|---|---|---|---|---|---|
| 1 | FE-1: Kit `handleSave` filter readOnly cả admin | 04 | frontend | Filter: `!(item.isReadOnly && !connectionIsAdmin)` | ✅ verify vòng 2 |
| 1 | FE-2: Sample `SettingControl` disabled hardcoded | 04 | frontend | `(item.isReadOnly && !isAdmin) \|\| readOnly` + `item.isReadOnly && !isAdmin` (InputText) | ✅ verify vòng 2 |
| 1 | FE-3: `ShellSettingPage` thiếu `isAdmin` | 04 | frontend | `detectIsAdmin(shell)` đọc JWT role claims → truyền qua `configureShellSetting` | ✅ verify vòng 2 |

## Vòng sửa 2 — (FE không có fix mới, chỉ BE)

Không có góp ý FE mới ở vòng 2.

## Vòng 3 — Verify

### Bảng verify (phần FE)

| # | Điểm | AC | Trạng thái | Ghi chú |
|---|---|---|---|---|
| 1 | FE-1: Kit `handleSave` admin bypass | SET-AC-026 | ✅ | Line 235: `!(item.isReadOnly && !connectionIsAdmin)` |
| 2 | FE-2: Sample `SettingControl` disabled | SET-AC-026 | ✅ | Line 359 + 422 |
| 3 | FE-3: `ShellSettingPage` truyền `isAdmin` | SET-AC-026 | ✅ | `detectIsAdmin` + `configureShellSetting` |

### Góp ý mới

| # | Mức | Vị trí | AC | Góp ý | Đề xuất |
|---|---|---|---|---|---|
| R3-1 | ghi chú | `Sample/clients/web/src/pages/SettingPage.tsx#handleSave:131` | SET-AC-026 | Sample standalone `SettingPage.handleSave` vẫn filter `!item.isReadOnly` cứng (TODO comment). Chỉ ảnh hưởng Sample standalone — ShellSettingPage dùng kit, không bị. | Sửa khi Sample standalone cần admin bypass; không gấp. |

### Kết luận vòng 3

**0 phải sửa, 0 nên sửa mới, 1 ghi chú (giống BE review).** 3/3 điểm FE verify ✅. Review vòng 3 đạt.
