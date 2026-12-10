# WF-004 Bước 06 — Autotest E2E module OrgStructure

**Status:** done
**Output:** `autotest/sample/integrations/contracts/org-structure-models.ts`, `autotest/sample/integrations/sample/org-structure-api.client.ts`, `autotest/sample/application/org-structure/org-structure.workflow.ts`, `autotest/sample/composition/client-registry.ts` (sửa), `autotest/sample/composition/bootstrap.ts` (sửa), `autotest/sample/tests/api/org-structure.spec.ts`

## Kết quả

- `OrgStructureApiClient` — ~30 method cover toàn bộ API module (units, legal-entities, unit-types, job-titles, templates, members)
- Đăng ký vào `client-registry.ts` (`SampleClients.orgStructure`) và `bootstrap.ts` (`SampleApp.orgStructure`, 16 workflow function) theo đúng pattern các module khác (orgProfile, orgSettings…)
- `org-structure.spec.ts`: 11 E2E test case dùng `app.orgStructure.*` trực tiếp — CRUD unit type, job title, units (create/update/move/activate), legal entity, template preview, descendants, member summary — mỗi test tự dọn dữ liệu (set inactive, không có API xoá cứng)

## Bằng chứng

```
cd autotest/sample && npx tsc --noEmit
(không output — compile thành công)
```

- Chạy `tsc --noEmit` 2 lần: lần đầu ngay sau khi viết file mới (pass), lần hai sau khi thêm `orgStructure` vào `bootstrap.ts`/`client-registry.ts` (pass)
- `Grep "orgStructure"` trong `composition/` xác nhận đăng ký đủ: 2 dòng trong `client-registry.ts`, 20 dòng trong `bootstrap.ts` (type + 16 impl)
- Chưa chạy `npx playwright test --grep @org-structure` thật — cần host chạy, đã ghi doc-debt #3 (autotest E2E chưa chạy với host thật), không phải gap của bước này
