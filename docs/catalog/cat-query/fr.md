---
kind: FR
module: CAT
feature: cat-query
---

# Truy vấn effective — Chức năng

> Luật nghiệp vụ: [BR cat-query](./br.md). Use case: [UC cat-query](./uc.md). Tiêu chí chấp nhận: [AC cat-query](./ac.md).

## CAT-FR-003 — Truy vấn danh mục effective

- Để làm gì: Trả danh sách mục đã gộp 3 tầng scope (System + Tenant + Org), mục trùng mã lấy tầng gần nhất. Id mỗi mục = Id bản gốc (ổn định). Mục bị ẩn không có trong kết quả.
- Ai dùng: Mọi actor (xem dropdown, danh sách) và consumer module (truy vấn in-process)
- Use case: `CAT-UC-001`
- Luật đi kèm: `CAT-BR-007` (gộp 3 tầng), `CAT-BR-009` (Id gốc, data tầng gần nhất), `CAT-BR-006` (tenant con không kế thừa tenant cha)
