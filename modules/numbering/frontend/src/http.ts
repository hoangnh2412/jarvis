import { platformHttp } from '@platform/core'

function unwrapApiBody<T>(body: unknown): T {
  if (body && typeof body === 'object' && 'code' in body && 'data' in body) {
    return (body as { data: T }).data
  }
  return body as T
}

export async function numberingRequest<T = unknown>(
  method: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE',
  url: string,
  data?: unknown,
  params?: Record<string, unknown>,
): Promise<T> {
  const response = (await platformHttp.request({
    method,
    url,
    data,
    params,
  })) as { data: unknown }
  return unwrapApiBody<T>(response.data)
}

export const numberingHttp = {
  get: <T = unknown>(url: string, params?: Record<string, unknown>) =>
    numberingRequest<T>('GET', url, undefined, params),
  post: <T = unknown>(url: string, data?: unknown) =>
    numberingRequest<T>('POST', url, data),
  put: <T = unknown>(url: string, data?: unknown) =>
    numberingRequest<T>('PUT', url, data),
  patch: <T = unknown>(url: string, data?: unknown) =>
    numberingRequest<T>('PATCH', url, data),
  delete: <T = unknown>(url: string) =>
    numberingRequest<T>('DELETE', url),
}
