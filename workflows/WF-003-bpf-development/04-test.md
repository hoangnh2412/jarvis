# WF-003 Bước 04 — Test case

**Status:** done

## Kết quả

- `docs/business-profile/bpf-core/tc.md`: 11 TC trỏ 11 AC
- 7 TC đã có test tự động (unit test) — Pass
- 3 TC chưa tự động (cần mock lock/permission, API effective chưa có)
- 1 TC autotest API (org-structure.spec.ts)

## Bằng chứng

- File: `docs/business-profile/bpf-core/tc.md`
- Unit test: 87/87 passed (từ bước 02)
- Autotest spec: `autotest/sample/tests/api/org-structure.spec.ts` cập nhật taxCode
