import path from 'node:path'
import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vite'
import tailwindcss from '@tailwindcss/vite'
import { reactPlugin } from '@platform/core/vite/react'
import { nodeEnvPlugin } from '@platform/core/vite/nodeEnv'
import { buildPlatformResolve, HOST_OPTIMIZE_DEPS } from '@platform/core/vite/hostResolve'

const hostRoot = path.dirname(fileURLToPath(import.meta.url))
const platformRoot = path.resolve(hostRoot, '../../..')

// Monorepo, resolve từ SOURCE (không phải package npm): kit + module (orgs, orgstructure, setting)
// alias thẳng tới `src/index.ts` của chúng, và mọi peer dep của kit (react, react-router-dom,
// react-hook-form, zod, PrimeReact…) alias về MỘT bản tại `frameworks/frontend/node_modules` —
// đúng cách Sample/clients/web đang dùng, tránh lỗi "Invalid hook call" / "Two different types
// with this name exist" do npm không hoist dependency của package `file:` lên node_modules của app.
const platformResolve = buildPlatformResolve(hostRoot, platformRoot, 'src')

// `@tanstack/react-query` không nằm trong danh sách PLATFORM_PACKAGES (orgstructure tự khai báo
// riêng) — app cũng tạo `QueryClient` ở main.tsx, phải cùng MỘT bản với orgstructure, không thì
// `useQuery` trong OrgStructurePage không thấy `QueryClientProvider` của app (context khác instance).
const reactQueryDir = path.resolve(hostRoot, 'node_modules/@tanstack/react-query').replace(/\\/g, '/')

// `primereact` (bare, không @scope) cũng không nằm trong PLATFORM_PACKAGES của `buildPlatformResolve`
// (chỉ có trong `dedupe`, không alias — comment trong hostResolve.ts nói "PrimeReact 11 không có
// file entry `.`" nên cố tình bỏ alias cho dev optimizeDeps). Nhưng `modules/settings/frontend` và
// các module khác import `primereact/select`, `primereact/inputtext` trực tiếp — ancestor lookup từ
// module `file:` không tới được `frameworks/frontend/node_modules`, vỡ lúc build (rolldown resolve).
// Tự thêm alias, cùng cách `platformPackageAlias` làm với các package khác.
const primereactDir = path.resolve(platformRoot, 'frameworks/frontend/node_modules/primereact').replace(/\\/g, '/')

export default defineConfig({
  plugins: [reactPlugin(), tailwindcss(), nodeEnvPlugin()],
  resolve: {
    ...platformResolve,
    dedupe: [...platformResolve.dedupe, '@tanstack/react-query'],
    alias: [
      ...platformResolve.alias,
      { find: '@tanstack/react-query', replacement: reactQueryDir },
      { find: /^primereact(\/.*)?$/, replacement: `${primereactDir}$1` },
    ],
  },
  optimizeDeps: {
    include: [...HOST_OPTIMIZE_DEPS],
  },
  server: {
    // fs.allow theo PACKAGE ROOT (không phải src/) — alias peer dep trỏ vào node_modules của kit,
    // nằm NGOÀI src/, là thư mục anh em của nó.
    fs: {
      allow: [
        hostRoot,
        path.resolve(platformRoot, 'frameworks/frontend'),
        path.resolve(platformRoot, 'modules/orgs/frontend'),
        path.resolve(platformRoot, 'modules/orgstructure/frontend'),
        path.resolve(platformRoot, 'modules/settings/frontend'),
      ],
    },
  },
})
