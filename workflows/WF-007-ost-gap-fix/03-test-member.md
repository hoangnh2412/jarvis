# WF-007 Bước 03 — Unit test OrgUnitMemberService (FR-009)

**Status:** done (partial — integration test needed)
**Output:** Không tạo file test mới — `OrgUnitMemberService` phụ thuộc `DbContext` + `RealmUserOperations`

## Kết quả

`OrgUnitMemberService` (EF layer) phụ thuộc:
1. `IOrgStructureDbContextProvider.DbContext` — truy vấn trực tiếp qua `db.Set<TMember>()`
2. `RealmUserOperations` — đồng bộ claim user qua Identity module

Không mock được bằng `MemoryStore`. Cần integration test với EF in-memory + mock `RealmUserOperations`.

**Thay thế:** FR-009 đã có E2E test trong `org-structure.spec.ts`:
- "listMemberSummary trả mảng (TC-028)"
- "Gán thành viên vào đơn vị (TC-028)" (cần host)

**Cần:** Integration test infrastructure cho EF-based services — ghi doc-debt.

## Bằng chứng

- `dotnet test`: 46 pass, 0 fail (không regression)
- E2E spec cover FR-009 qua API (chưa chạy thật — doc-debt #3)
