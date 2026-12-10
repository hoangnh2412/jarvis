import { currentAccessRealm, readTokenRealmClaim, type AccessRealm } from './realm'

/**
 * Khoá localStorage theo realm. App và Platform giữ phiên riêng:
 * đăng nhập / đăng xuất bên này không đụng khoá của bên kia.
 */
export const TOKEN_STORAGE_KEYS = {
  app: {
    accessToken: 'jarvis.app.access_token',
    refreshToken: 'jarvis.app.refresh_token',
  },
  platform: {
    accessToken: 'jarvis.platform.access_token',
    refreshToken: 'jarvis.platform.refresh_token',
  },
} as const satisfies Record<AccessRealm, { accessToken: string; refreshToken: string }>

function readItem(key: string): string | null {
  if (typeof localStorage === 'undefined') return null
  return localStorage.getItem(key)
}

/** Access token của `realm` — mặc định realm của URL hiện tại. */
export function getAccessToken(realm: AccessRealm = currentAccessRealm()): string | null {
  return readItem(TOKEN_STORAGE_KEYS[realm].accessToken)
}

export function setAccessToken(token: string, realm: AccessRealm) {
  localStorage.setItem(TOKEN_STORAGE_KEYS[realm].accessToken, token)
}

/** Refresh token của `realm` — mặc định realm của URL hiện tại. */
export function getRefreshToken(realm: AccessRealm = currentAccessRealm()): string | null {
  return readItem(TOKEN_STORAGE_KEYS[realm].refreshToken)
}

export function setRefreshToken(token: string, realm: AccessRealm) {
  localStorage.setItem(TOKEN_STORAGE_KEYS[realm].refreshToken, token)
}

/** Xoá token của đúng một realm (mặc định realm của URL hiện tại); realm kia giữ nguyên. */
export function clearAccessToken(realm: AccessRealm = currentAccessRealm()) {
  localStorage.removeItem(TOKEN_STORAGE_KEYS[realm].accessToken)
  localStorage.removeItem(TOKEN_STORAGE_KEYS[realm].refreshToken)
}

/** Có access token của `realm` và claim `realm` trong token (nếu có) khớp. */
export function isAuthenticated(realm: AccessRealm = currentAccessRealm()): boolean {
  const token = getAccessToken(realm)
  if (!token) return false
  const claim = readTokenRealmClaim(token)
  return claim === null || claim === realm
}

/** `exp` của JWT đã qua hoặc sắp tới trong 15 giây. Token không đọc được thì không coi là hết hạn. */
export function isAccessTokenExpired(token: string): boolean {
  const part = token.split('.')[1]
  if (!part) return false
  try {
    const padded = part.replace(/-/g, '+').replace(/_/g, '/')
    const payload = JSON.parse(atob(padded)) as { exp?: number }
    if (typeof payload.exp !== 'number') return false
    return payload.exp * 1000 <= Date.now() + 15_000
  } catch {
    return false
  }
}
