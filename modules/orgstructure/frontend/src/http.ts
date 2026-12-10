import { platformHttp } from '@platform/core'
import { getOrgStructureConfig } from './config'

export type OrgStructureRequestOptions = {
  /** false khi request phải để host tự lấy tenant của user, không gửi header phạm vi đang lưu. */
  attachScope?: boolean
  /** Gửi header phạm vi cố định (vd. host chọn sẵn phạm vi cho request này). */
  scopeHeadersOverride?: Record<string, string>
  params?: Record<string, unknown>
  headers?: Record<string, string>
}

function unwrapApiBody<T>(body: unknown): T {
  if (body && typeof body === 'object' && 'code' in body && 'data' in body) {
    return (body as { data: T }).data
  }
  return body as T
}

export function getAccessToken(): string | null {
  return localStorage.getItem(getOrgStructureConfig().tokenStorageKey)
}

export async function orgRequest<T = unknown>(
  method: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE',
  url: string,
  data?: unknown,
  options?: OrgStructureRequestOptions,
): Promise<T> {
  const config = getOrgStructureConfig()
  const attachScope = options?.attachScope ?? true
  const accessToken = getAccessToken()
  if (attachScope && accessToken && config.beforeRequest) {
    await config.beforeRequest(url)
  }

  const scopeHeaders = options?.scopeHeadersOverride
    ?? (attachScope ? config.getScopeHeaders?.() ?? {} : {})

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

export const orgHttp = {
  get: <T = unknown>(url: string, options?: OrgStructureRequestOptions) =>
    orgRequest<T>('GET', url, undefined, options),
  post: <T = unknown>(url: string, data?: unknown, options?: OrgStructureRequestOptions) =>
    orgRequest<T>('POST', url, data, options),
  put: <T = unknown>(url: string, data?: unknown, options?: OrgStructureRequestOptions) =>
    orgRequest<T>('PUT', url, data, options),
  patch: <T = unknown>(url: string, data?: unknown, options?: OrgStructureRequestOptions) =>
    orgRequest<T>('PATCH', url, data, options),
  delete: <T = unknown>(url: string, options?: OrgStructureRequestOptions) =>
    orgRequest<T>('DELETE', url, undefined, options),
}
