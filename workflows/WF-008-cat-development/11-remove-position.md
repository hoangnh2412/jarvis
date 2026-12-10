# Bước 11 — Xoá OrgChartPosition (DEC-REQ-009)

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 06-ost-refactor |

## Bằng chứng

- `dotnet build` — 0 errors
- `dotnet test --filter OrgStructure` — 39 passed
- `grep IPositionEntity|OrgChartPosition` (trừ migration Designer) — 0 matches

## Output

**Xoá:** IPositionEntity.cs, OrgChartPosition.cs, PositionDescriptor, CreatePositionInput, UpdatePositionInput, PositionBody, PositionUpdateBody, 5 method position (Manager), 4 method (Store), 3 endpoint (Controller), 4 test, TestPosition, 2 error codes

**Sửa:** 14 file — IOrgStructureStore (bỏ TPosition), IOrgStructureManager, OrgStructureManager, OrgStructureStore, OrgStructureController, PlatformTenantDbContext, PlatformHostExtensions, ModelBuilder extensions, tests

**Migration:** DROP TABLE org_structure_position

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| `dotnet build` exit 0 | ✅ |
| `dotnet test` xanh | ✅ 39 passed |
| grep Position → 0 | ✅ |
| Swagger không còn /positions | ✅ 3 endpoint xoá |
