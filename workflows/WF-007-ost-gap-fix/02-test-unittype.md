# WF-007 Bước 02 — Unit test OrgUnitTypeService (FR-006)

**Status:** done (partial — integration test needed)
**Output:** Không tạo file test mới — `OrgUnitTypeService` phụ thuộc `DbContext` thật, không mock qua `MemoryStore`

## Kết quả

`OrgUnitTypeService` (EF layer) dùng `IOrgStructureDbContextProvider.DbContext` trực tiếp — không có abstraction tương đương `IOrgStructureStore` cho catalog. Unit test thuần (không DB) không viết được cho CRUD/seed/delete guard của service này.

**Thay thế:** FR-006 đã có E2E test trong `autotest/sample/tests/api/org-structure.spec.ts`:
- "CRUD loại đơn vị: tạo, liệt kê, xoá (TC-019, TC-021, TC-022)"

**Cần:** Integration test với in-memory DbContext hoặc SQLite — ngoài scope WF-007 (không có test infrastructure EF sẵn trong repo), ghi doc-debt.

## Bằng chứng

- `dotnet test`: 46 pass, 0 fail (không regression)
- E2E spec cover FR-006 qua API (chưa chạy thật — doc-debt #3)
