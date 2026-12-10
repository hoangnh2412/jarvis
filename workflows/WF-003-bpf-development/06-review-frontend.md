# WF-003 Bước 06 — Review frontend

**Status:** done

## Findings

Reviewed diff `fb5a258..e89329b` (10 file FE + autotest scope).

| # | Finding | Severity | Verdict |
|---|---|---|---|
| 1 | `design/_shared/prototype-app/src/mocks/platformHttpMock.ts` còn 13 reference `legalEntityId` | Nit | Prototype mock, không block — sửa khi cần prototype mới |

## Kết luận

- **Không có rủi ro** — rename legalEntityId → businessProfileId, taxId → taxCode nhất quán
- OrgUnit type, mapUnit, createOrgUnit, updateOrgUnit: đổi đúng
- LegalEntity type + LegalEntityWriteInput: taxCode required
- OrgStructurePage: 10 reference đổi đúng, không còn legalEntityId trong modules/
- legalEntityForm.ts: mapping taxId → taxCode
- Autotest contracts + API client + spec: đồng bộ
- 0 reference `legalEntityId` còn lại trong `modules/`

**PASS** — không block.
