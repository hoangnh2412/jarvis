---
kind: BR
module: CAT
feature: cat-seed
---

# Dữ liệu mặc định — Luật nghiệp vụ

> Quyết định thiết kế chi tiết: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md). Thuật ngữ: [business-glossary](../../_governance/business-glossary.md).

| ID | Luật |
|---|---|
| `CAT-BR-032` | Nhóm và mục mặc định được **tạo sẵn** khi cài đặt hệ thống (scope System, `isSystem = true`). Nhóm/mục `isSystem` không xoá được. |
| `CAT-BR-033` | Nhóm seed mặc định: |

| Group code | Tên | parentGroupCode | Ghi chú |
|---|---|---|---|
| `JOB_TITLE` | Chức danh | — | Kỹ sư, Kế toán viên… |
| `JOB_POSITION` | Chức vụ | — | TGĐ > GĐ > Trưởng phòng… (cha-con nội bộ) |
| `JOB_GRADE` | Ngạch | — | G1, G2, G3… |
| `JOB_STEP` | Bậc | `JOB_GRADE` | Bậc 1, 2, 3 thuộc ngạch |
| `UNIT_TYPE` | Loại đơn vị | — | Phòng, Ban, Nhóm, Bộ phận… |
