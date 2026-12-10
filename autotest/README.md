# Jarvis Autotest

Platform **test-time** (TypeScript): không nằm trong `Jarvis.sln`, không đi vào runtime Host.

| Package / folder | Vai trò |
|------------------|---------|
| `@jarvis/autotest` (`core/`) | Contract engine-agnostic — xem [core/README.md](core/README.md) |
| `@jarvis/autotest.playwright` (`playwright/`) | Satellite Playwright — `PlaywrightTransport`, `PlaywrightBrowserDriver` |
| `sample/` | Consumer SAD §17 chống Host [`Sample/`](../Sample/) (API + SPA). **Không** copy vào `Sample/clients/` |

Keyword **`automation`** dành cho Agent/AI — không đặt `@jarvis/automation*`.

## Cài đặt

```bash
cd autotest
npm install
npm run build
npx playwright install chromium   # cho sample UI
```

Unit test core:

```bash
npm run test:unit
```

## Sample (cần Sample Host đang chạy)

```bash
dotnet run --project Sample
cd autotest/sample
cp .env.example .env
npm test                 # API + UI
npm run test:api
npm run test:ui
npm run test:smoke
npm run test:lock        # khoá tenant/org (D4) — TẠO dữ liệu, chỉ cần PLATFORM_*
npm run test:child-tenant  # chuyển sang tenant con giữ quyền tenant gốc (D2.1) — TẠO dữ liệu, cần PLATFORM_* + APP_*
npm run test:catalog     # tạo tenant/org kèm admin ban đầu (D3) — TẠO dữ liệu, chỉ cần PLATFORM_*
npm run test:list        # liệt kê test, không cần Host
```

Điền `.env` theo `.env.example` — đúng 8 biến, tiền tố theo phạm vi. Không còn tài khoản mock — dùng tài khoản thật của Host:

| Nhóm biến | Dùng cho |
|-----------|----------|
| `COMMON_API_URL`, `COMMON_WEB_URL` | Gốc API Host và gốc SPA — **bắt buộc cả hai**, thiếu là lỗi cấu hình (không có URL mặc định) |
| `APP_USERNAME`, `APP_PASSWORD`, `APP_TENANT_ID`, `APP_ORG_ID` | Đăng nhập site App; user phải gắn đúng `OrgId` |
| `PLATFORM_USERNAME`, `PLATFORM_PASSWORD` | Đăng nhập site Platform; cần quyền xem / tạo / khoá tenant, org, settings |

Thiếu biến nào thì test cần biến đó tự skip kèm lý do. Dữ liệu phụ (tenant/org để khoá, tenant con, admin ban đầu) không có biến riêng — spec tự tạo bằng `PLATFORM_*`. API key bị từ chối ở API App/Platform (97001) và org thuộc tenant khác (97002) đã có unit test backend, không còn trong sample.

`tests/api/catalog-admin.spec.ts` (`@catalog`, `npm run test:catalog` hoặc `npm run test:api -- --grep @catalog`) **tạo dữ liệu thật**: tenant + org mã `at-…` kèm admin ban đầu, rồi đăng nhập App bằng admin đó. Không có API xoá — khi xong, test khoá tenant vừa tạo ở mức `readWrite` để tài khoản không đăng nhập được nữa. Không chạy trên môi trường thật.

`tests/api/lock.spec.ts` (`@lock`, `npm run test:lock`) cũng **tạo dữ liệu thật** và chỉ cần `PLATFORM_*`: tạo tenant gốc mã `at-…` + một org trong đó (kèm admin ban đầu); admin của org là user App dùng để kiểm khoá ghi (`access_mode=readonly`, PUT 403 97004) và khoá đọc-ghi (403 98014 / 98015) ở cả hai mức tenant / org. Mỗi case trả khoá về `none`; khi xong khoá tenant ở mức `readWrite`. Không chạy trên môi trường thật.

`tests/api/child-tenant.spec.ts` (`@child-tenant`, `npm run test:child-tenant`) cũng **tạo dữ liệu thật** và cần cả `PLATFORM_*` + `APP_*`: dùng phiên Platform tạo tenant **con** mã `at-…` dưới `APP_TENANT_ID` và một org trong tenant con (kèm admin ban đầu ngẫu nhiên), rồi user `APP_*` gửi `X-Tenant-Id` / `X-Org-Id` của tenant con để kiểm TH2 giữ quyền tenant gốc và `/app/orgs` thấy org tenant con kèm `tenantId` (D2.1, DEC-ARC-009). Khi xong, test khoá tenant con ở mức `readWrite`. Không chạy trên môi trường thật. Hợp đồng đang kiểm: [ADR realm-scope-lock](../docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md).
