// import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { PrimeReactProvider } from '@primereact/core'
import { kitPrimeReactConfig, Toaster } from '@platform/core'
import { DEFAULT_IDENTITY_ROUTES, configureIdentity } from '@platform/identity'
import { configureOrgStructure } from '@platform/orgstructure'
import {
  configureNotificationAuth,
  configureNotificationOrg,
  configureNotificationRealtime,
  configureNotificationTenant,
} from '@platform/notifications'
import {
  clearLoginScope,
  currentAccessRealm,
  getAccessToken,
  getLoginOrgId,
  getLoginTenantId,
  setLoginScope,
  setupSampleAccountAuth,
  TOKEN_STORAGE_KEYS,
} from './auth'
import { getApiScopeHeaders } from './auth/apiScope'
import {
  configureImportExportHttp,
  resolveImportExportTenantId,
} from '@platform/importexport'
import { configureSampleHttp } from './constants'
import './index.css'
import App from './App.tsx'

configureSampleHttp()
setupSampleAccountAuth()
// Phiên App và Platform tách khoá lưu theo realm của URL (ADR realm-scope-lock D1).
configureIdentity({
  getScopeHeaders: getApiScopeHeaders,
  loginPath: DEFAULT_IDENTITY_ROUTES.appLogin,
  getRealm: currentAccessRealm,
  tokenStorageKey: (realm) => TOKEN_STORAGE_KEYS[realm].accessToken,
  refreshTokenStorageKey: (realm) => TOKEN_STORAGE_KEYS[realm].refreshToken,
  sessionStoragePrefix: (realm) => `jarvis.${realm}.`,
  rememberScope: (tenantId, orgId) => setLoginScope({ tenantId, orgId }),
  clearScope: () => clearLoginScope('app'),
})
// Cơ cấu tổ chức chỉ thuộc App (ADR realm-scope-lock 5.1).
configureOrgStructure({
  getScopeHeaders: getApiScopeHeaders,
  tokenStorageKey: TOKEN_STORAGE_KEYS.app.accessToken,
})

const queryClient = new QueryClient()
configureNotificationAuth(() => getAccessToken())
configureNotificationTenant(getLoginTenantId)
configureNotificationOrg(getLoginOrgId)
// Tạm tắt SSE /sse/notifications trên Sample. Bật lại bằng enabled: true.
configureNotificationRealtime({ enabled: false })
configureImportExportHttp({
  // Same-origin Sample API — paths are `v1/...` relative to `/api/`
  baseURL:
    import.meta.env.VITE_IMPORT_EXPORT_API_URL ||
    import.meta.env.VITE_API_URL ||
    '/api/',
  // API import/export thuộc site App: gửi Bearer phiên App, không gửi API key (danh tính máy không mang realm).
  getAccessToken: () => getAccessToken('app'),
  getTenantId: () =>
    getLoginTenantId() || resolveImportExportTenantId(import.meta.env.VITE_TENANT_ID),
  getOrgId: () => getLoginOrgId() ?? undefined,
})

createRoot(document.getElementById('root')!).render(
  // <StrictMode>
    <BrowserRouter>
      <QueryClientProvider client={queryClient}>
        <PrimeReactProvider {...kitPrimeReactConfig}>
          <App />
          <Toaster />
        </PrimeReactProvider>
      </QueryClientProvider>
    </BrowserRouter>
  // </StrictMode>,
)
