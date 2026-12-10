import { platformHttp } from '@platform/core'
import { accessTokenStorageKey, getIdentityConfig, sessionKey, type IdentityRealm } from './config'

export type IdentityRequestOptions = {
  /** false khi request phải để host tự lấy tenant của user, không gửi header phạm vi đang lưu. */
  attachScope?: boolean
  /** Gửi header phạm vi cố định (vd. đăng nhập app sau khi chọn dropdown). */
  scopeHeadersOverride?: Record<string, string>
  params?: Record<string, unknown>
  headers?: Record<string, string>
}

function unwrapApiBody<T>(body: unknown): T {
  if (typeof body === 'string' && body.trimStart().startsWith('<')) {
    throw new Error('API người dùng không trả JSON. Host chưa đăng ký dịch vụ identity.')
  }
  if (body && typeof body === 'object' && 'code' in body && 'data' in body) {
    return (body as { data: T }).data
  }
  return body as T
}

function requestPath(url: string): string {
  if (url.startsWith('http')) {
    try {
      return new URL(url).pathname
    } catch {
      return url
    }
  }
  return url
}

function shouldAttachScopeHeaders(url: string): boolean {
  const path = requestPath(url)
  if (path.includes('/platform/')) return false
  if (path.includes('/account/login')) return false
  if (path.includes('/account/catalog')) return false
  if (path.includes('/system/install')) return false
  return true
}

/** Access token của `realm` — mặc định realm của trang đang mở. */
export function getAccessToken(realm?: IdentityRealm): string | null {
  return localStorage.getItem(accessTokenStorageKey(realm))
}

export async function identityRequest<T = unknown>(
  method: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE',
  url: string,
  data?: unknown,
  options?: IdentityRequestOptions,
): Promise<T> {
  const config = getIdentityConfig()
  const attachScope = options?.attachScope ?? true
  const accessToken = getAccessToken()
  if (attachScope && accessToken && config.beforeRequest) {
    await config.beforeRequest(url)
  }

  const scopeHeaders = options?.scopeHeadersOverride
    ?? (attachScope && shouldAttachScopeHeaders(url) ? config.getScopeHeaders?.() ?? {} : {})

  const response = (await platformHttp.request({
    method,
    url,
    data,
    params: options?.params,
    headers: {
      ...scopeHeaders,
      ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      ...options?.headers,
    },
  })) as { data: unknown }
  return unwrapApiBody<T>(response.data)
}

export const identityHttp = {
  get: <T = unknown>(url: string, options?: IdentityRequestOptions) =>
    identityRequest<T>('GET', url, undefined, options),
  post: <T = unknown>(url: string, data?: unknown, options?: IdentityRequestOptions) =>
    identityRequest<T>('POST', url, data, options),
  put: <T = unknown>(url: string, data?: unknown, options?: IdentityRequestOptions) =>
    identityRequest<T>('PUT', url, data, options),
  patch: <T = unknown>(url: string, data?: unknown, options?: IdentityRequestOptions) =>
    identityRequest<T>('PATCH', url, data, options),
  delete: <T = unknown>(url: string, options?: IdentityRequestOptions) =>
    identityRequest<T>('DELETE', url, undefined, options),
}

export { sessionKey }
