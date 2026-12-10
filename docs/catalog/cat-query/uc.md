---
kind: UC
module: CAT
feature: cat-query
---

# Truy vấn effective — Use case

> Luật nghiệp vụ: [BR cat-query](./br.md). Quyết định kiến trúc: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md).

## 1. Danh mục tác nhân

| Actor ID | Tên | Mô tả | Loại |
|----------|-----|-------|------|
| A1 | Platform admin | Quản trị nền tảng — scope System | Primary |
| A2 | Tenant admin | Quản trị khách thuê — scope Tenant | Primary |
| A3 | Org admin | Quản trị tổ chức — scope Org | Primary |
| A4 | Consumer module | Module tiêu thụ danh mục (OST, HR…) — in-process | System |

## 2. Danh sách use case

| UC ID | Tên | Actor chính | Priority | Trace (BR) |
|-------|-----|-------------|----------|------------|
| CAT-UC-001 | Xem danh mục effective | A3 (A1, A2) | Must | BR-007, BR-009 |

## 3. Đặc tả use case

### CAT-UC-001 — Xem danh mục effective

- Actor: Org admin (hoặc Tenant admin, Platform admin)
- Mục tiêu: Xem danh sách mục trong một nhóm, đã gộp 3 tầng scope, mục trùng mã lấy tầng gần nhất
- Điều kiện trước: Nhóm danh mục tồn tại (System seed hoặc đã tạo)
- Luồng chính:
  1. Admin mở danh mục, chọn nhóm (VD: Chức vụ)
  2. Hệ thống trả danh sách effective: gộp System + Tenant + Org, mục trùng mã → tầng gần nhất thắng
  3. Mỗi mục hiển thị: tên, mã, thứ tự, trạng thái, vị trí trong cây cha-con
  4. Mục bị ẩn (`isHidden`) không hiển thị trong danh sách
  5. Id mỗi mục = Id bản gốc (System/Tenant), không phải Id override
- Luồng lỗi:
  - Nhóm không tồn tại → hiển thị rỗng
- Luật liên quan: `CAT-BR-007`, `CAT-BR-009`, `CAT-BR-006`
