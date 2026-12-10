import { platformHttp } from '@platform/core'

/**
 * Thin HTTP wrapper for Catalog API.
 *
 * Catalog endpoints sit behind ambient scope headers (tenant/org) already
 * injected by `configurePlatformHttp.getScopeHeaders`.  No module-specific
 * header logic is needed — just unwrap the Jarvis `{ code, data }` envelope.
 */

function unwrapApiBody<T>(body: unknown): T {
  if (body && typeof body === 'object' && 'code' in body && 'data' in body) {
    return (body as { data: T }).data
  }
  return body as T
}

export async function catalogRequest<T = unknown>(
  method: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE',
  url: string,
  data?: unknown,
): Promise<T> {
  const response = (await platformHttp.request({
    method,
    url,
    data,
  })) as { data: unknown }
  return unwrapApiBody<T>(response.data)
}

export const catalogHttp = {
  get: <T = unknown>(url: string) =>
    catalogRequest<T>('GET', url),
  post: <T = unknown>(url: string, data?: unknown) =>
    catalogRequest<T>('POST', url, data),
  put: <T = unknown>(url: string, data?: unknown) =>
    catalogRequest<T>('PUT', url, data),
  delete: <T = unknown>(url: string) =>
    catalogRequest<T>('DELETE', url),
}
