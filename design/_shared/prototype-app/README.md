# Platform Prototype App

App Vite thật dùng component **thật** của `@platform/core` (và module `@platform/orgs`,
`@platform/orgstructure`, `@platform/setting`) — không phải HTML tĩnh vẽ lại giao diện. Mọi
animation, transition, behavior (dropdown, dialog, DataTable sort/filter, validation) đều là của
kit, 100% giống frontend thật.

## Vì sao cần mock HTTP thay vì "controlled props"

Một số page của kit hỗ trợ chế độ controlled (`items`/`loading` qua props — `TenantListPage`,
`OrgListPage`...), nhưng không phải page nào cũng vậy (`OrgProfilePage`, `OrgStructurePage`,
`SettingPage` luôn tự gọi API thật, không có prop ghi đè toàn bộ). Để mọi page chạy đúng y như
production — kể cả các page không hỗ trợ controlled — app này mock ở tầng HTTP:

- **`src/mocks/platformHttpMock.ts`** — gắn `axios-mock-adapter` vào `platformHttp` (cùng một axios
  instance mà Tenant, Org, OrgStructure dùng chung), có state trong bộ nhớ (tạo/sửa/khoá đều "dính"
  trong phiên chạy).
- **`src/mocks/settingsFetchMock.ts`** — `SettingPage` gọi `fetch()` thuần (không qua axios), nên
  mock riêng bằng cách bọc `window.fetch`.

## Chạy

```bash
npm install
npm run dev
```

Mở `http://localhost:5173/` — sidebar có 4 mục: Tenant, Tổ chức, Cơ cấu tổ chức, Cài đặt.

## Cảnh báo vô hại lúc `npm run dev`

```
Failed to resolve dependency: flatpickr, present in client 'optimizeDeps.include'
Failed to resolve dependency: @microsoft/fetch-event-source, present in client 'optimizeDeps.include'
```

Hai dòng này đến từ danh sách `HOST_OPTIMIZE_DEPS` của kit (gợi ý prebundle cho mọi host, kể cả
host không dùng notifications/flatpickr). App này không mount module Notifications nên bỏ qua
được — `npm run build` không báo lỗi, chứng tỏ import thật trong cây dùng (Setting module) vẫn tự
resolve `flatpickr` từ `node_modules` riêng của nó.

## Giới hạn

- Dữ liệu mock reset khi F5 (không persist).
- Một số luồng nghiệp vụ phức tạp (vd. kiểm tra vòng lặp khi đổi Org cha) được mock đơn giản hoá,
  không đúng 100% logic backend — chỉ đủ để xem UI/UX.
- Build sản phẩm thật (`npm run build`) không áp dụng cho app này — đây là app xem trước, không
  deploy.
