import { getAccessToken } from './accessToken'
import { currentAccessRealm, readTokenRealmClaim, type AccessRealm } from './realm'

export type { AccessRealm }

/** Claim `realm` của token đang lưu cho `realm` — mặc định realm của URL hiện tại. */
export function getAccessTokenRealm(realm: AccessRealm = currentAccessRealm()): AccessRealm | null {
  const token = getAccessToken(realm)
  if (!token) return null
  return readTokenRealmClaim(token)
}
