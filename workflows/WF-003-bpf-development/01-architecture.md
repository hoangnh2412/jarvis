# WF-003 Bước 01 — Thiết kế SAD / ERD / API spec

**Status:** done
**Output:** `docs/business-profile/bpf-core/sad.md`

## Kết quả

- ERD bảng `business_profile`: 18 trường lõi (MST bắt buộc), Id PK, tenant_id, org_id, audit fields
- Constraints: UNIQUE(tenant_id, org_id, tax_code), UNIQUE(owner_type, owner_id)
- Sửa `org_unit`: thêm `business_profile_id` FK nullable, bỏ `legal_entity_id`
- Bỏ bảng: `legal_entity`, `org_chart_position`
- API: 11 endpoint (org-profile 2, tenant-profile 2, business-profiles CRUD 4, unit gắn/bỏ 2, effective 1)
- Migration plan: 6 bước
- Truy vết: FR-001…003 → 11 API → AC-001…011

## Bằng chứng

- Commit `db8e42c` — docs(bpf): SAD bpf-core — ERD business_profile + API 11 endpoint
- File: `docs/business-profile/bpf-core/sad.md` — ERD + API spec đầy đủ
- Review: anh hoangnh duyệt trong chat 2026-12-02 (trước khi chốt workflow)
