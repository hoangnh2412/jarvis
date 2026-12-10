# WF-003 Bước 02 — Backend entity + TaxCode + xoá LegalEntityId

**Status:** done

## Kết quả

- OrgProfileEntity: Id PK, TenantId, OrgId, TaxCode (required), audit fields (CreatedBy, UpdatedBy)
- Implement IEntity<Guid>, ITenantEntity, ILogCreatedEntity, ILogUpdatedEntity
- Unique: (TenantId, OrgId, TaxCode), (OwnerType, OwnerId)
- Validation: TaxCode required (98705), TaxCode duplicate (98706)
- Domain layer resolve TenantId/OrgId via ICurrentTenantAccessor + ICurrentOrgAccessor
- OrgUnit: BusinessProfileId thay LegalEntityId — xoá hết reference cũ
- ABAC claim rename: LegalEntityId → BusinessProfileId
- 22 file sửa, 87/87 test passed

## Bằng chứng

- Commit `fb5a258` — feat(bpf,ost): WF-003 step 02
- `dotnet build` 0 error
- `dotnet test --filter "OrgProfile|OrgStructure|Architecture|Setting"` 87/87 passed
- 22 fail pre-existing ở module không liên quan (ImportExport, Workflow, SignalR)

## Ghi chú cho bước kế

- Migration files chưa tạo — cần khi triển khai
- Frontend vẫn dùng `legalEntityId` — sửa ở bước 03
- userId truyền Guid.Empty vào store — cần tích hợp auth claims
- Claim ABAC đổi `"LegalEntityId"` → `"BusinessProfileId"` — cần data migration
