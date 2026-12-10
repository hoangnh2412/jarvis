---
kind: BR
module: CAT
feature: cat-query
---

# Truy vấn effective — Luật nghiệp vụ

> Quyết định thiết kế chi tiết: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md). Thuật ngữ: [business-glossary](../../_governance/business-glossary.md).

| ID | Luật |
|---|---|
| `CAT-BR-006` | **Tenant con không kế thừa** danh mục từ tenant cha. Mỗi tenant là phạm vi riêng. Ví dụ: Công ty ABC tạo chức vụ "Phó Tổng" ở scope Tenant — Chi nhánh HN (tenant con) không nhìn thấy "Phó Tổng". |
| `CAT-BR-007` | Khi truy vấn danh mục cho một Org, hệ thống trả **tất cả mục** từ 3 tầng: System + Tenant của Org + Org đó. Mục trùng mã thì tầng gần nhất (Org > Tenant > System) được ưu tiên — xem mục Override trong feature [cat-override](../cat-override/br.md). |
| `CAT-BR-009` | Khi truy vấn, hệ thống trả **định danh (Id) của mục gốc** (tầng cao nhất — System hoặc Tenant), nhưng **dữ liệu (tên, thứ tự, metadata…) lấy từ tầng gần nhất**. Module tiêu thụ lưu Id mục gốc → Id ổn định vĩnh viễn, không ảnh hưởng khi tạo/xoá override. Mục do Org/Tenant tự tạo mới (không phải override) → trả Id của chính nó. |
