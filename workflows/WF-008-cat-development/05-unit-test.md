# Bước 05 — Unit test: merge, override, cycle, edge case

| Mục | Giá trị |
|-----|---------|
| Owner | backend-developer |
| Status | done |
| Phụ thuộc | 03-domain-logic |

## Bằng chứng

`dotnet test UnitTest/UnitTest.csproj --filter "FullyQualifiedName~UnitTest.Catalog"` — **43 passed, 0 failed**.

## Output

| File | Tests | Nội dung |
|------|-------|---------|
| `UnitTest/Catalog/InMemoryCatalogDbContext.cs` | — | Test double EF InMemory |
| `UnitTest/Catalog/CatalogMergeTests.cs` | 15 | 3-scope merge, effectiveId=System, hidden filter, parent resolve, tenant isolation |
| `UnitTest/Catalog/CatalogWriteTests.cs` | 16 | CRUD, duplicate code, code immutable, delete system/in-use, override/revert/hide |
| `UnitTest/Catalog/CycleValidatorTests.cs` | 6 | No cycle OK, direct/indirect cycle reject, override cycle |
| `UnitTest/Catalog/CatalogUsageGuardTests.cs` | 6 | No checker→allow, checker true→conflict, multiple checkers |

## BR coverage

| BR | Test |
|----|------|
| CAT-BR-006 | MergeTests: tenant child isolation |
| CAT-BR-009 | MergeTests: effectiveId = System Id |
| CAT-BR-013 | WriteTests: delete in-use → conflict |
| CAT-BR-014 | WriteTests: cannot delete higher scope |
| CAT-BR-015 | WriteTests: hide with children → conflict |
| CAT-BR-022 | CycleValidatorTests: direct + indirect cycle |
| CAT-BR-023 | MergeTests: parent resolve from override / base |
| CAT-BR-026 | WriteTests: code immutable |
| CAT-BR-032 | WriteTests: delete system → conflict |

## Đối chiếu acceptance

| Tiêu chí | Kết quả |
|----------|---------|
| Mỗi AC có ≥ 1 assertion | ✅ 43 tests covering key ACs |
| Edge case E1–E5 tested | ✅ hide with children, cycle detect, override thắng, multi-org |
| `dotnet test` xanh | ✅ 43 passed |
| `dotnet build` exit 0 | ✅ |

## Ghi chú

- CatalogErrorCode đổi range 986xx → 972xx (fix trùng IdentityAdminErrorCode)
