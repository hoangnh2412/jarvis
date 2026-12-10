# WF-003 Bước 03 — Frontend legalEntityId → businessProfileId, taxId → taxCode

**Status:** done

## Kết quả

- OrgUnit type + mapUnit + createOrgUnit + updateOrgUnit: legalEntityId → businessProfileId
- LegalEntity type + LegalEntityWriteInput: taxId → taxCode (required)
- OrgStructurePage: all draft/editor references updated
- legalEntityForm.ts: taxId → taxCode mapping
- Autotest contracts + API client + workflow + spec: updated

## Bằng chứng

- Commit `e89329b` — feat(bpf,ost): WF-003 step 03
- 0 reference `legalEntityId` remaining in `modules/`
- 10 files changed
