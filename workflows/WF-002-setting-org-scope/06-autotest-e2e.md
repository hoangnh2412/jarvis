# 06-autotest-e2e — Autotest E2E cho Setting 3 phạm vi

> **WF-002** · step `06-autotest-e2e` · owner `quality-control`
> Skill: `minipower-test-strategy`

## Files changed

| File | Thay đổi |
|---|---|
| `autotest/sample/integrations/contracts/models.ts` | Thêm `SettingFormItem` interface (13 trường + `inheritedFrom`) |
| `autotest/sample/integrations/sample/org-settings-api.client.ts` | **Mới** — `OrgSettingsApiClient`: getGroups, getForm, saveGroup + raw variants |
| `autotest/sample/composition/client-registry.ts` | Thêm `orgSettings: OrgSettingsApiClient` vào `SampleClients` |
| `autotest/sample/composition/bootstrap.ts` | Thêm `SettingFormItem` import, 5 org-settings methods vào `SampleApp.settings` |
| `autotest/sample/application/settings/list-groups.workflow.ts` | Thêm 5 org workflow functions: list/probe groups, get/getRaw form, save group |
| `autotest/sample/tests/api/org-settings.spec.ts` | **Mới** — 3 test: Org nhóm, Org form+save, kế thừa phạm vi |

## Tiêu chí

- [x] Scenario Org xem/sửa cài đặt riêng (SET-UC-005): 2 test (`Org xem danh sách nhóm`, `Org xem form + lưu giá trị riêng`)
- [x] Scenario kế thừa Platform → Tenant → Org (SET-AC-004, AC-016): 1 test (`Kế thừa phạm vi — Org chưa đặt nhận giá trị từ Platform/Tenant`)
- [x] `tsc --noEmit` 0 error ở `autotest/sample/`

## Bằng chứng

```
$ cd autotest/sample && npx tsc --noEmit
(no output — 0 error)
```

Lưu ý: spec viết xong, `tsc` pass, nhưng **chưa chạy thực** (cần Host + `.env`). Khi anh chuẩn bị xong `.env` + `dotnet run --project Sample`, chạy:

```bash
cd autotest/sample
npm run test:api -- --grep "org-settings"
```
