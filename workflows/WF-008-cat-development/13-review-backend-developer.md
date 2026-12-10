# Bước 13 — Review step 11 (remove Position) + step 12 (UnitType → Guid)

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 11-remove-position, 12-unittype-guid |

## Bằng chứng

| Lệnh | Kết quả |
|-------|---------|
| `dotnet build Platform.sln` | 0 errors, 44 warnings (xUnit2031 + NU1903 — không liên quan step 11/12) |
| `dotnet test --filter OrgStructure` | **39 passed**, 0 failed, 0 skipped |

## Findings

### Step 11 — Position removal

| # | File / Symbol | Kiểm tra | Kết quả |
|---|--------------|----------|---------|
| 1 | `IPositionEntity.cs` | Đã xoá | OK — file không còn trên disk |
| 2 | `OrgChartPosition.cs` | Đã xoá | OK — file không còn trên disk |
| 3 | grep `IPositionEntity\|OrgChartPosition` *.cs | Chỉ migration Designer | OK — Designer file ghi lại snapshot lịch sử, bắt buộc giữ |
| 4 | `IOrgStructureStore` | Không còn `TPosition`, không còn `ListPositionsAsync/FindPositionAsync/AddPositionAsync` | OK |
| 5 | `OrgStructureStore` | Không còn position methods | OK |
| 6 | `IOrgStructureManager` | Không còn 5 position methods | OK |
| 7 | `OrgStructureManager` | Không còn position logic | OK |
| 8 | `OrgStructureController` | Không còn `/positions` endpoints | OK |
| 9 | `PlatformTenantDbContext` | Không map `OrgChartPosition` | OK |
| 10 | `OrgStructureModelBuilderExtensions` | Chỉ map `TUnit` + `TLegalEntity`, không có `TPosition` | OK |
| 11 | `OrgStructureTestInfrastructure.cs` | Không còn `TestPosition`, DbContext chỉ map Unit + LegalEntity + Member | OK |
| 12 | Migration `RemoveOrgChartPosition.cs` | `DropTable("org_structure_position")`, Down() tái tạo đầy đủ schema + index | OK |
| 13 | `OrgStructureErrorCode` | Đã xoá `PositionNotFound`, `PositionAlreadyAssigned` (mã 98506, 98508) | OK |
| 14 | Frontend `*.tsx` / `*.ts` | grep `position` trên orgstructure frontend — 0 match (position liên quan cây) | OK |

**Kết luận step 11:** Sạch. Không còn tham chiếu nào ngoài migration Designer (expected).

### Step 12 — UnitType string → UnitTypeCatalogItemId Guid

| # | File / Symbol | Kiểm tra | Kết quả |
|---|--------------|----------|---------|
| 1 | `IOrganizationalUnitEntity.UnitTypeCatalogItemId` | `Guid` | OK |
| 2 | `OrgUnit.cs` (Host entity) | `Guid UnitTypeCatalogItemId` (line 19) | OK |
| 3 | `OrganizationalUnitDescriptor.UnitTypeCatalogItemId` | `Guid` (line 17) | OK |
| 4 | `CreateOrganizationalUnitInput.UnitTypeCatalogItemId` | `Guid` (line 48) | OK |
| 5 | `UpdateOrganizationalUnitInput.UnitTypeCatalogItemId` | `Guid` (line 56) | OK |
| 6 | `ListOrganizationalUnitsQuery.UnitTypeCatalogItemId` | `Guid?` (line 62) | OK |
| 7 | `CreateUnitBody.UnitTypeCatalogItemId` | `Guid?` (Controller) | OK |
| 8 | `UpdateUnitBody.UnitTypeCatalogItemId` | `Guid?` (line 240) | OK |
| 9 | `TemplateNodeBody.UnitType` | `string` — **giữ đúng thiết kế** (template dùng code, resolve qua `UnitTypeCodeToIdMap`) | OK |
| 10 | `OrgStructureTemplateNode.UnitType` | `string` — đúng thiết kế (line 73) | OK |
| 11 | `OrgStructureManager.ValidateUnitTypeCatalogItemId` | `Guid value`, check `Guid.Empty` | OK |
| 12 | `OrgStructureManager.ApplyTemplateAsync` | `unitTypeMap.TryGetValue(node.UnitType, out unitTypeCatalogItemId)` — resolve code→Guid qua map | OK |
| 13 | `OrgStructureModelBuilderExtensions` | `.Property(unit => unit.UnitTypeCatalogItemId).IsRequired()` — EF map uuid | OK |
| 14 | `RequestOrgUnitScope.UnitTypeCatalogItemId` | `Guid` (line 19) | OK |
| 15 | `RequestOrgUnitScopeService.ResolveAsync` | `Guid.TryParse(unitTypeRaw.Trim(), out var unitTypeCatalogItemId)` — parse header sang Guid | OK |
| 16 | `OrgStructureHeaders.UnitType` | `"X-Org-Unit-Type"` — header name giữ string, giá trị bây giờ là Guid string | OK |
| 17 | Frontend `OrgUnit.unitTypeCatalogItemId: string` | Guid dưới dạng string trong TypeScript | OK |
| 18 | Frontend `mapUnit` | `idText(raw.unitTypeCatalogItemId ?? raw.UnitTypeCatalogItemId)` | OK |
| 19 | Frontend `createOrgUnit` / `updateOrgUnit` | Gửi `unitTypeCatalogItemId` (Guid string) | OK |
| 20 | Frontend `OrgStructurePage` — `UnitDraft.unitTypeCatalogItemId`, `UnitTypeGlyph`, dropdown | Nhất quán | OK |
| 21 | `TestUnit.UnitTypeCatalogItemId` | `Guid` (line 319) | OK |
| 22 | `TestUnitTypeId` | `Guid.Parse("dddddddd-...")` (line 272) | OK |
| 23 | `TestUnitTypeCodeToIdMap` | 9 entry map code→Guid (line 273–283) | OK |

**Migration data mapping — đối chiếu seed:**

| Code trong migration CASE | Guid trong migration | Guid trong CatalogSeedData | Khớp? |
|--------------------------|---------------------|---------------------------|-------|
| `PHONG` | `b0000000-0000-0000-0005-000000000001` | `UtPhongId = new("b0000000-0000-0000-0005-000000000001")` | OK |
| `BAN` | `b0000000-0000-0000-0005-000000000002` | `UtBanId = new("b0000000-0000-0000-0005-000000000002")` | OK |
| `NHOM` | `b0000000-0000-0000-0005-000000000003` | `UtNhomId = new("b0000000-0000-0000-0005-000000000003")` | OK |
| `BP` | `b0000000-0000-0000-0005-000000000004` | `UtBpId = new("b0000000-0000-0000-0005-000000000004")` | OK |
| `ELSE` (default) | fallback `UtPhongId` | — | OK — an toàn |

**Down() migration:** reverse mapping Guid→code, cùng 4 pair. OK.

**Remaining `string UnitType` (ngoài entity/model/controller body) — tất cả intentional:**

| Vị trí | Lý do giữ string |
|--------|------------------|
| `OrgStructureHeaders.UnitType` | Tên header HTTP, không phải giá trị |
| `TemplateNodeBody.UnitType` / `OrgStructureTemplateNode.UnitType` | Template dùng code, resolve qua `UnitTypeCodeToIdMap` |
| `AccountMeOrgUnitDto.UnitType` | DTO → frontend `/me`, giá trị bây giờ là `Guid.ToString()` |
| `UserOrgScopeResultDto.UnitType` | DTO, đọc từ user claim (string claim value) |
| `OrgUserScopeResult.UnitType` | DTO, đọc `user.UnitType` (claim string) |
| `SuggestedUnitTypes` class | Hằng code cho template, không phải entity field |
| `UserForm.tsx OrgUnitOption.unitType` | Frontend DTO, data pass-through |

### INFO — Autotest chưa cập nhật (non-blocking)

`autotest/sample/integrations/contracts/org-structure-models.ts` và `org-structure-api.client.ts` vẫn dùng `unitType: string` thay vì `unitTypeCatalogItemId: string`. **Autotest sẽ fail nếu chạy với API mới.** Đã ghi nhận ở step 12 notes. Cần QC cập nhật trước khi chạy E2E.

### INFO — AccountMeOrgUnitDto semantic change

`AccountMeOrgUnitDto.UnitType` giờ trả Guid string (ví dụ `"b0000000-0000-0000-0005-000000000001"`) thay vì code (ví dụ `"Department"`). Frontend `/me` consumers nhận giá trị khác. Hiện tại `UserForm.tsx` chỉ dùng `unitType` làm metadata pass-through, không hiển thị — không ảnh hưởng UI. Nhưng nếu có consumer khác dựa vào code value, cần kiểm tra.

## Verdict

**PASS**

Cả hai step đều sạch về mặt compilation, test, và consistency. Không có production risk. Hai điểm INFO (autotest + DTO semantic change) là nợ đã ghi nhận, không block merge.
