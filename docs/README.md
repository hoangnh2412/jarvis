# Tài liệu Platform

Mục lục tài liệu **chung** cho monorepo. Quyết định kiến trúc nằm ở [`_shared/adr/`](_shared/adr/README.md); tổng quan repo ở [`README.md`](../README.md).

## Đọc theo vai trò

| Bạn là… | Đọc trước |
|--------|-----------|
| Dev mới vào team | [`dev-guide/getting-started.md`](./_shared/guide/dev-guide/getting-started.md) → [`dev-guide/capability-map.md`](./_shared/guide/dev-guide/capability-map.md) → guide phần đang làm |
| Dev tích hợp / maintain | [`dev-guide/`](./_shared/guide/dev-guide/_index.md) + ADR khi đụng quyết định thiết kế |
| PM / BA / lead (overview) | [`dev-guide/capability-map.md`](./_shared/guide/dev-guide/capability-map.md) |

## Cấu trúc

| Thư mục | Mục đích |
|---------|----------|
| [`_shared/guide/dev-guide/`](./_shared/guide/dev-guide/_index.md) | Hướng dẫn kỹ thuật, onboarding, capability map (cho engineer) |
| [`_shared/guide/admin-guide/`](./_shared/guide/admin-guide/_index.md) | Hướng dẫn quản trị (cho ops) |
| [`_shared/guide/user-guide/`](./_shared/guide/user-guide/_index.md) | Hướng dẫn sử dụng (cho end-user) |
| [`_shared/adr/`](./_shared/adr/README.md) | ADR — quyết định kiến trúc |
| [`_shared/sad/`](./_shared/sad/_index.md) | SAD — kiến trúc giải pháp |
| [`_shared/brd.md`](./_shared/brd.md) | BRD — module, scope, in/out |
| [`{module}/{feature}/`](.) | Tài liệu nghiệp vụ theo module/feature |

## Tài liệu ngoài mục lục

| Nội dung | Vị trí |
|----------|--------|
| SAD / OpenAPI module | `modules/*/doc/` |
| Frontend kit `@platform/core` | [`frameworks/frontend/docs/`](../frameworks/frontend/docs/) |
| Chi tiết sát một package .NET | `frameworks/*/doc/` (khi có) — dev-guide tóm tắt + link |

## Quy ước ghi doc mới

- Onboarding / "ngày đầu", how-to, diagram, DI, Sample → `_shared/guide/dev-guide/`
- Overview tính năng cho stakeholder → `_shared/guide/dev-guide/capability-map.md`
- Hướng dẫn quản trị / vận hành → `_shared/guide/admin-guide/`
- Hướng dẫn sử dụng cho end-user → `_shared/guide/user-guide/`
- Thay đổi kiến trúc có trade-off → ADR mới trong `_shared/adr/`, guide chỉ link ADR
