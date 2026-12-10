---
id: OST-FR-001
kind: FR
module: OST
feature: ost-unit-crud
title: Quản lý đơn vị tổ chức
priority: Must
traces:
  refines: [OST-UC-001, OST-UC-002, OST-UC-003]
---

# Quản lý đơn vị tổ chức — Chức năng

## OST-FR-001 — Tạo đơn vị

- Để làm gì: Thêm phòng ban mới vào cây cơ cấu — đơn vị gốc hoặc đơn vị con dưới một đơn vị cha.
- Ai dùng: Quản trị Org
- Use case: `OST-UC-001` — Quản trị Org "Công ty A" thêm Phòng Kế toán dưới Ban Giám đốc.
- Luật đi kèm: `OST-BR-001` (thuộc một Org), `OST-BR-002` (mã duy nhất), `OST-BR-003` (cây, không vòng), `OST-BR-004` (loại đơn vị, pháp nhân hoạt động)

## OST-FR-002 — Sửa đơn vị

- Để làm gì: Cập nhật mã, tên, loại, pháp nhân gắn kèm của đơn vị đã có.
- Ai dùng: Quản trị Org
- Use case: `OST-UC-002` — Đổi tên Phòng Kế toán thành Phòng Tài chính – Kế toán.
- Luật đi kèm: `OST-BR-002` (mã duy nhất khi đổi mã), `OST-BR-004` (pháp nhân phải hoạt động)

## OST-FR-003 — Di chuyển đơn vị

- Để làm gì: Đổi đơn vị cha — phục vụ sáp nhập, tái cơ cấu — hoặc đưa lên thành đơn vị gốc.
- Ai dùng: Quản trị Org
- Use case: `OST-UC-003` — Sáp nhập Phòng Kế toán từ dưới Ban Giám đốc sang dưới Khối Tài chính.
- Luật đi kèm: `OST-BR-005` (cùng Org, không vòng, cha mới hoạt động)
