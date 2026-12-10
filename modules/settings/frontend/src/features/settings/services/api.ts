import { fetchOrThrow } from '@platform/core'
import type {
  SettingConnection,
  SettingFormItem,
  SettingGroup,
} from '../types'

type ApiEnvelope<T> = {
  data?: T
}

type RequestOptions = {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE'
  body?: unknown
  requiresTenant?: boolean
}

const connectionPatch: Partial<SettingConnection> = {}

/** Host bắt buộc gọi trước khi dùng SettingPage hoặc API client (apiBase, tenantId, …). */
export function configureSettingConnection(patch: Partial<SettingConnection>) {
  if (patch.apiBase !== undefined) connectionPatch.apiBase = patch.apiBase
  if (patch.tenantId !== undefined) connectionPatch.tenantId = patch.tenantId
  if (patch.apiKey !== undefined) connectionPatch.apiKey = patch.apiKey
  if (patch.headers !== undefined) connectionPatch.headers = patch.headers
  if (patch.requiresTenant !== undefined) connectionPatch.requiresTenant = patch.requiresTenant
  if (patch.orgId !== undefined) connectionPatch.orgId = patch.orgId
  if (patch.readOnly !== undefined) connectionPatch.readOnly = patch.readOnly
  if (patch.isAdmin !== undefined) connectionPatch.isAdmin = patch.isAdmin
}

export function getSettingConnection(): SettingConnection {
  const connection: SettingConnection = {
    apiBase: connectionPatch.apiBase ?? '',
    tenantId: connectionPatch.tenantId ?? '',
    apiKey: connectionPatch.apiKey ?? '',
    headers: connectionPatch.headers,
    requiresTenant: connectionPatch.requiresTenant,
    orgId: connectionPatch.orgId,
    readOnly: connectionPatch.readOnly,
    isAdmin: connectionPatch.isAdmin,
  }

  if (!connection.apiBase.trim()) {
    throw new Error(
      'Module Setting chưa được cấu hình: host phải gọi configureSettingConnection({ apiBase, tenantId, ... }) trước khi gọi API.',
    )
  }

  return connection
}

export async function getSettingGroups(connection: SettingConnection) {
  return request<SettingGroup[]>(connection, '/groups', {
    requiresTenant: false,
  })
}

export async function getSettingForm(
  connection: SettingConnection,
  group: string,
) {
  return request<SettingFormItem[]>(
    connection,
    `/form?group=${encodeURIComponent(group)}`,
  )
}

export async function saveSettingGroup(
  connection: SettingConnection,
  group: string,
  values: Record<string, string>,
) {
  return request(connection, `/group/${encodeURIComponent(group)}`, {
    method: 'PUT',
    body: { values },
  })
}

export async function deleteSetting(
  connection: SettingConnection,
  key: string,
) {
  return request<void>(connection, `/${encodeURIComponent(key)}`, {
    method: 'DELETE',
  })
}

async function request<T>(
  connection: SettingConnection,
  path: string,
  options: RequestOptions = {},
): Promise<T> {
  const requiresTenant = options.requiresTenant !== false && connection.requiresTenant !== false
  const tenantId = connection.tenantId.trim()
  if (requiresTenant && !tenantId) {
    throw new Error('Nhập Tenant ID trước khi đọc hoặc thay đổi Setting.')
  }

  const headers = new Headers({ Accept: 'application/json' })
  if (tenantId) headers.set('X-Tenant-Id', tenantId)
  const orgId = connection.orgId?.trim()
  if (orgId) headers.set('X-Org-Id', orgId)
  if (connection.apiKey.trim()) {
    headers.set('X-API-KEY', connection.apiKey.trim())
  }
  const extraHeaders =
    typeof connection.headers === 'function' ? connection.headers() : connection.headers
  if (extraHeaders) {
    for (const [name, value] of Object.entries(extraHeaders)) {
      if (value) headers.set(name, value)
    }
  }
  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json')
  }

  const base = connection.apiBase.trim().replace(/\/+$/, '')
  if (!base) throw new Error('API base không được để trống.')

  const response = await fetchOrThrow(`${base}${path}`, {
    method: options.method ?? 'GET',
    headers,
    body:
      options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  const text = await response.text()
  let payload: ApiEnvelope<T> | T | string | null = null
  if (text) {
    try {
      payload = JSON.parse(text) as ApiEnvelope<T> | T
    } catch {
      payload = text
    }
  }

  if (
    payload &&
    typeof payload === 'object' &&
    Object.prototype.hasOwnProperty.call(payload, 'data')
  ) {
    return (payload as ApiEnvelope<T>).data as T
  }

  return payload as T
}
