import { configurePlatformHttp } from '@platform/core'
import { configureOrgStructure } from '@platform/orgstructure'
import { configureSettingConnection } from '@platform/setting'

/**
 * Gọi MỘT lần ở main.tsx, trước render — trước cả khi gắn mock HTTP.
 * baseURL rỗng + prefix 'v1/...' trong mỗi module ⇒ mọi request thật sự đi qua `/v1/...`
 * (BASE_URL mặc định của kit), đúng cái mà `platformHttpMock` canh theo.
 */
export function configureAppHttp() {
  configurePlatformHttp({
    baseURL: import.meta.env.VITE_API_URL,
  })

  // orgStructure dùng access token trong localStorage để tự gắn Authorization — prototype không có
  // đăng nhập thật, set một token giả để module không bỏ qua bước gắn scope header.
  configureOrgStructure({
    tokenStorageKey: 'platform.prototype.access_token',
    getScopeHeaders: () => ({}),
  })
  localStorage.setItem('platform.prototype.access_token', 'prototype-token')

  configureSettingConnection({
    apiBase: '/v1/app/settings',
    tenantId: 'demo-tenant',
    requiresTenant: true,
  })
}
