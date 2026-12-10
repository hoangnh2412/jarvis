# WF-003 Bước 05 — Review backend

**Status:** done

## Findings

Reviewed diff `bedb580..fb5a258` (22 file BPF scope).

| # | Finding | Severity | Verdict |
|---|---|---|---|
| 1 | `OrgProfileService.SaveAsync` truyền `Guid.Empty` cho userId — chưa tích hợp ICurrentUser | Nit | Chấp nhận — wiring auth claims ở task riêng (doc-debt #14) |
| 2 | `EfOrgProfileStore` mất trailing newline cuối file | Nit | Cosmetic, không ảnh hưởng |

## Kết luận

- **Không có rủi ro production** — TaxCode required + unique enforce đúng
- Entity implement 4 marker interface đúng convention
- PK chuyển sang Id, unique constraints đúng
- Error code 98705/98706 đúng block 987xx
- Domain logic ở service (resolve tenant/org), store chỉ persist
- `dotnet test` 87/87 passed trong vùng ảnh hưởng
- LegalEntityId xoá sạch khỏi OrgUnit + mọi reference

**PASS** — không block.
