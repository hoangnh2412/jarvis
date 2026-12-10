---
id: OST-UC-005
title: "~~Quản lý pháp nhân~~ — DEPRECATED, xem BPF"
traces:
  satisfies:
    - BPF-BR-001
    - BPF-BR-003
---

# ~~OST-UC-005 — Quản lý pháp nhân~~ — DEPRECATED

> **DEC-REQ-010 (2026-12-02):** Gom Legal Entity vào Business Profile (BPF). UC này không còn ý nghĩa riêng — hành vi tương đương nằm ở module BPF:
>
> - Tạo / sửa hồ sơ → `BPF-UC-002` (sửa), `BPF-UC-003` (tạo pháp nhân cho OrgUnit)
> - Vô hiệu hoá → Đã loại bỏ (không còn ý nghĩa khi OrgUnit vẫn gắn)
> - Gắn pháp nhân vào đơn vị → `BPF-BR-003` (1:1 + thừa kế cây)
