import { TENANT_LOCK_LEVEL, platformHttp, type TenantLockLevelValue } from '@platform/core'
import { decodeAccessTokenClaims } from '@platform/identity'
import { getAccessToken } from './accessToken'
import { extractApiData } from './apiHelpers'

/** Claim tenant mặc định của backend (`TenantClaimName` không cấu hình → `ClaimTypes.GroupSid`). */
const TENANT_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/groupsid'
const ORG_CLAIM = 'org_id'

const LOCK_LEVEL_VALUES: readonly string[] = Object.values(TENANT_LOCK_LEVEL)

export type AppScopeTenant = {
  id: string
  code: string
  name: string
  parentId: string | null
  lockLevel: TenantLockLevelValue
  /** Mức khoá thật trên chuỗi cha → con; `readWrite` thì không đứng vào được (backend trả 97005). */
  effectiveLockLevel: TenantLockLevelValue
}

export type AppScopeOrg = {
  id: string
  tenantId: string
  code: string
  name: string
  effectiveLockLevel: TenantLockLevelValue
}

/** Tenant/org gốc của phiên — lấy từ claim token, không lấy từ phạm vi đang chọn. */
export type TokenScope = {
  tenantId: string
  orgId: string
}

/** Mức khoá trên dây là chuỗi camelCase `none | write | readWrite`; giá trị lạ coi là khoá hẳn để không mở nhầm. */
function readLockLevel(value: unknown): TenantLockLevelValue {
  if (typeof value === 'string' && LOCK_LEVEL_VALUES.includes(value)) return value as TenantLockLevelValue
  return TENANT_LOCK_LEVEL.readWrite
}

function readText(value: unknown): string {
  return typeof value === 'string' ? value.trim() : value == null ? '' : String(value)
}

function asRows(payload: unknown): Record<string, unknown>[] {
  if (!Array.isArray(payload)) return []
  return payload.filter((row): row is Record<string, unknown> => Boolean(row) && typeof row === 'object')
}

function mapTenant(raw: Record<string, unknown>): AppScopeTenant {
  const parent = readText(raw.parentId ?? raw.ParentId)
  return {
    id: readText(raw.id ?? raw.Id),
    code: readText(raw.code ?? raw.Code),
    name: readText(raw.name ?? raw.Name),
    parentId: parent || null,
    lockLevel: readLockLevel(raw.lockLevel ?? raw.LockLevel),
    effectiveLockLevel: readLockLevel(raw.effectiveLockLevel ?? raw.EffectiveLockLevel),
  }
}

function mapOrg(raw: Record<string, unknown>): AppScopeOrg {
  return {
    id: readText(raw.id ?? raw.Id),
    tenantId: readText(raw.tenantId ?? raw.TenantId),
    code: readText(raw.code ?? raw.Code),
    name: readText(raw.name ?? raw.Name),
    effectiveLockLevel: readLockLevel(raw.effectiveLockLevel ?? raw.EffectiveLockLevel),
  }
}

/** Tenant/org trong token App đang lưu. Token thiếu claim hoặc hỏng → `null`. */
export function getTokenScope(): TokenScope | null {
  const claims = decodeAccessTokenClaims(getAccessToken('app'))
  const tenantId = readText(claims?.[TENANT_CLAIM])
  const orgId = readText(claims?.[ORG_CLAIM])
  if (!tenantId || !orgId) return null
  return { tenantId, orgId }
}

/**
 * Catalog gọi với phạm vi GỐC của token: `/app/tenants` trả subtree của tenant đang đứng,
 * nếu gửi phạm vi con đang chọn thì mất tenant cha và không quay về được.
 */
function rootScopeHeaders(scope: TokenScope | null): Record<string, string> {
  if (!scope) return {}
  return { 'X-Tenant-Id': scope.tenantId, 'X-Org-Id': scope.orgId }
}

/** Tenant của phiên + mọi tenant con (không có connection string). */
export async function listAppScopeTenants(scope: TokenScope | null): Promise<AppScopeTenant[]> {
  const response = await platformHttp.get('v1/app/tenants', { headers: rootScopeHeaders(scope) })
  return asRows(extractApiData<unknown>(response)).map(mapTenant).filter((row) => row.id)
}

/** Org của tenant phiên và các tenant con; lọc theo `tenantId` ở client. */
export async function listAppScopeOrgs(scope: TokenScope | null): Promise<AppScopeOrg[]> {
  const response = await platformHttp.get('v1/app/orgs', { headers: rootScopeHeaders(scope) })
  return asRows(extractApiData<unknown>(response)).map(mapOrg).filter((row) => row.id)
}

export function isScopeLocked(item: { effectiveLockLevel: TenantLockLevelValue }): boolean {
  return item.effectiveLockLevel === TENANT_LOCK_LEVEL.readWrite
}

/** Nhãn `Mã — Tên`; trùng nhau hoặc thiếu thì hiện cái còn lại. */
export function formatScopeLabel(item: { id: string; code: string; name: string }): string {
  const name = item.name.trim()
  const code = item.code.trim()
  if (name && code && name !== code) return `${code} — ${name}`
  return name || code || item.id
}
