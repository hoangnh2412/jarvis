---
kind: doc-index
title: Hướng dẫn phát triển
writer_default: solution-architect
sections:
  - file: getting-started.md
    title: Bắt đầu — clone, build, chạy Sample
    status: done
  - file: capability-map.md
    title: Bản đồ capability Platform
    status: done
  - file: authentication/README.md
    title: Authentication — tổng quan kỹ thuật
    status: done
  - file: multitenancy/request-scope.md
    title: Request scope — header Tenant & Org
    status: done
---

# Hướng dẫn phát triển — đầu mục

Tài liệu kỹ thuật cho engineer xây hệ thống trên Platform.

| Tài liệu | Nội dung |
|-----------|----------|
| [getting-started.md](./getting-started.md) | Setup môi trường, chạy Sample |
| [capability-map.md](./capability-map.md) | Bản đồ capability / tính năng Platform |
| [authentication/](./authentication/README.md) | Luồng AuthN, appsettings, storage, current user |
| [multitenancy/](./multitenancy/request-scope.md) | Request scope: header Tenant & Org |

Quyết định kiến trúc: [`_shared/adr/`](../../adr/README.md).
