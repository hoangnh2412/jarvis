import { currentAccessRealm, type AccessRealm } from './realm'

const TENANT_KEY = 'jarvis.tenant_id'
const ORG_KEY = 'jarvis.org_id'

export function getLoginTenantId(): string | null {
  if (typeof localStorage === 'undefined') return null
  const value = localStorage.getItem(TENANT_KEY)?.trim()
  return value || null
}

export function getLoginOrgId(): string | null {
  if (typeof localStorage === 'undefined') return null
  const value = localStorage.getItem(ORG_KEY)?.trim()
  return value || null
}

export function setLoginScope(scope: { tenantId: string; orgId: string }) {
  localStorage.setItem(TENANT_KEY, scope.tenantId)
  localStorage.setItem(ORG_KEY, scope.orgId)
}

/** Phạm vi tenant/org chỉ thuộc phiên App — đăng xuất Platform không xoá phạm vi của App. */
export function clearLoginScope(realm: AccessRealm = currentAccessRealm()) {
  if (realm !== 'app') return
  localStorage.removeItem(TENANT_KEY)
  localStorage.removeItem(ORG_KEY)
}

/**
 * Header phạm vi cho mọi request App. Chỉ gửi khi có CẢ tenant lẫn org:
 * backend từ chối (403) request chỉ mang một trong hai header (ADR realm-scope-lock TH2).
 */
export function getLoginScopeHeaders(): Record<string, string> {
  const tenantId = getLoginTenantId()
  const orgId = getLoginOrgId()
  if (!tenantId || !orgId) return {}
  return { 'X-Tenant-Id': tenantId, 'X-Org-Id': orgId }
}
