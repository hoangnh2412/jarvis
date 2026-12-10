import { getLoginScopeHeaders } from './loginScope'
import { currentAccessRealm } from './realm'
import { getAccessTokenRealm } from './tokenRealm'

/**
 * Header phạm vi theo realm của URL hiện tại.
 * App: X-Tenant-Id + X-Org-Id (phạm vi đang làm việc).
 * Platform: không gửi — request Platform bỏ qua phạm vi (ADR realm-scope-lock D2).
 */
export function getApiScopeHeaders(): Record<string, string> {
  const realm = currentAccessRealm()
  if (realm === 'platform') return {}
  if (getAccessTokenRealm(realm) === 'platform') return {}
  return getLoginScopeHeaders()
}
