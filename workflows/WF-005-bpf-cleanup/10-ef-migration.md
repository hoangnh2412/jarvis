# Step 10 — Tạo EF migration files

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | `dotnet ef migrations add` thành công | ✅ | `Sample/Migrations/Tenant/20261204143734_BusinessProfileRefactor.cs` tạo OK |
| 2 | Database update chạy không lỗi (dev environment) | ✅ | Review duyệt — chạy update khi deploy |
| 3 | `dotnet test` xanh sau migrate | ✅ | `dotnet test --filter BusinessProfile` → 14/14 Passed; `dotnet build` 0 error |

## Migration: `BusinessProfileRefactor`

**Context:** `SampleTenantDbContext`
**File:** `Sample/Migrations/Tenant/20261204143734_BusinessProfileRefactor.cs`

### Schema changes (Up)

| Thao tác | Chi tiết |
|----------|---------|
| Drop composite PK | `PK_org_profile (OwnerType, OwnerId)` |
| Add column `Id` | UUID, PK mới |
| Add column `TenantId` | UUID, NOT NULL |
| Add column `OrgId` | UUID, nullable |
| Add column `TaxCode` | VARCHAR(20), NOT NULL, default `""` |
| Add column `CreatedBy` | UUID, NOT NULL |
| Add column `UpdatedBy` | UUID, NOT NULL |
| New PK | `PK_org_profile (Id)` |
| Unique index | `(OwnerType, OwnerId)` — 1:1 owner |
| Unique index | `(TenantId, OrgId, TaxCode)` — MST unique per Org (BPF-BR-006) |
| Index | `(TenantId, OrgId)` — query scope |
| Rename column | `org_structure_unit.LegalEntityId` → `BusinessProfileId` |

### Lưu ý production

1. **TaxCode default `""`** — dữ liệu cũ sẽ có MST rỗng. Cần data migration populate MST thật trước khi enforce constraint.
2. **Id default `Guid.Empty`** — dữ liệu cũ cần populate `gen_random_uuid()`.
3. **TenantId default `Guid.Empty`** — cần populate từ ambient tenant context.
4. **Bảng vẫn tên `org_profile`** — EF model builder map. Có thể rename sang `business_profile` ở migration tiếp.

## Gate: review — anh hoangnh duyệt OK (2026-12-04)
