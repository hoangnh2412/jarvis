import { platformHttp } from '@platform/core'
import {
  ORG_APP_API_PATH,
  ORG_ID_HEADER,
  ORG_PLATFORM_API_PATH,
  ORG_TENANT_HEADER,
} from '../constants'
import type {
  CreateOrgAppPayload,
  CreateOrgPayload,
  ListOrgsParams,
  OrgApiSurface,
  OrgLockLevelValue,
  UpdateOrgPayload,
} from '../types'

export const orgHttp = platformHttp

type OrgRequestScope = {
  tenantId?: string
  orgId?: string
}

let scopeOverride: OrgRequestScope = {}

/**
 * Host tiêm tenant / org làm việc cho API App khi không dùng `getScopeHeaders` của `configurePlatformHttp`.
 * Không có giá trị mặc định: không tiêm thì header phạm vi do `platformHttp` của host gắn.
 */
export function configureOrgRequestScope(scope: OrgRequestScope) {
  scopeOverride = {
    tenantId: scope.tenantId?.trim() || undefined,
    orgId: scope.orgId?.trim() || undefined,
  }
}

function apiPath(surface: OrgApiSurface) {
  return surface === 'app' ? ORG_APP_API_PATH : ORG_PLATFORM_API_PATH
}

/** Platform bỏ qua phạm vi (ADR realm-scope-lock D2) — chỉ App gửi header tenant / org đã tiêm. */
function scopeHeaders(surface: OrgApiSurface) {
  const headers: Record<string, string> = {}
  if (surface === 'platform') return headers
  if (scopeOverride.tenantId) headers[ORG_TENANT_HEADER] = scopeOverride.tenantId
  if (scopeOverride.orgId) headers[ORG_ID_HEADER] = scopeOverride.orgId
  return headers
}

function listQuery(surface: OrgApiSurface, params?: ListOrgsParams) {
  const query: Record<string, string> = {}
  const search = params?.search?.trim()
  if (search) query.search = search
  if (params?.lockLevel) query.lockLevel = params.lockLevel
  const tenantId = params?.tenantId?.trim()
  if (surface === 'platform' && tenantId) query.tenantId = tenantId
  return query
}

/**
 * Danh sách org. `surface` bắt buộc: Platform đọc toàn catalog (lọc `tenantId` tuỳ chọn),
 * App đọc org của tenant đang làm việc.
 */
export function callListOrgs(surface: OrgApiSurface, params?: ListOrgsParams) {
  return orgHttp.get(apiPath(surface), {
    params: listQuery(surface, params),
    headers: scopeHeaders(surface),
  })
}

/** Một org theo id — không gửi `tenantId` (id duy nhất toàn catalog). */
export function callGetOrg(surface: OrgApiSurface, id: string) {
  return orgHttp.get(`${apiPath(surface)}/${id}`, {
    headers: scopeHeaders(surface),
  })
}

/**
 * Tạo org — chỉ Platform; tenant chủ trong body, chọn tường minh (ADR realm-scope-lock D3).
 * `initialAdmin` bắt buộc — host tạo user `ORG_ADMIN` gán org; `parentId` = org cha cùng tenant (DEC-ARC-009).
 */
export function callCreateOrg(data: CreateOrgPayload) {
  return orgHttp.post(ORG_PLATFORM_API_PATH, {
    code: data.code,
    name: data.name,
    tenantId: data.tenantId,
    parentId: data.parentId ?? null,
    initialAdmin: data.initialAdmin,
  })
}

/** Sửa org — chỉ Platform; không gửi `tenantId`. */
export function callUpdateOrg(id: string, data: UpdateOrgPayload) {
  return orgHttp.put(`${ORG_PLATFORM_API_PATH}/${id}`, {
    code: data.code,
    name: data.name,
  })
}

/** Đặt mức khoá riêng của org; trả descriptor mới. Chỉ Platform, không có API xoá (ADR realm-scope-lock D3, D4). */
export function callSetOrgLock(id: string, level: OrgLockLevelValue) {
  return orgHttp.patch(`${ORG_PLATFORM_API_PATH}/${id}/lock`, { level })
}

// --- App CRUD (ORG-AC-026..034): quản trị tenant tạo/sửa/khoá Org trong nhánh tenant đang làm việc ---

/**
 * ORG-AC-026: tạo Org trong ambient tenant (JWT). Không gửi `tenantId` trong body.
 * `initialAdmin` bắt buộc (BR-004). `parentId` = org cha cùng tenant (ORG-AC-028 chặn cha ngoài nhánh).
 */
export function callCreateOrgApp(data: CreateOrgAppPayload) {
  return orgHttp.post(ORG_APP_API_PATH, {
    code: data.code,
    name: data.name,
    parentId: data.parentId ?? null,
    initialAdmin: data.initialAdmin,
  }, { headers: scopeHeaders('app') })
}

/** ORG-AC-029: sửa tên Org. Org ngoài ambient tenant → 404 (ORG-AC-030). */
export function callUpdateOrgApp(id: string, data: UpdateOrgPayload) {
  return orgHttp.put(`${ORG_APP_API_PATH}/${id}`, {
    code: data.code,
    name: data.name,
  }, { headers: scopeHeaders('app') })
}

/** ORG-AC-031/032/033: khoá/mở khoá Org trong ambient tenant. Org ngoài scope → 404. */
export function callSetOrgLockApp(id: string, level: OrgLockLevelValue) {
  return orgHttp.patch(`${ORG_APP_API_PATH}/${id}/lock`, { level }, { headers: scopeHeaders('app') })
}
