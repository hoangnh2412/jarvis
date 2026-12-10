import { shellFromPathname, type ShellId } from '../routing/shellPaths'

/** Realm của phiên đăng nhập — trùng tên shell: App (`/app/*`) và Platform (`/platform/*`). */
export type AccessRealm = ShellId

/** Realm của trang đang mở: `/platform` hoặc `/platform/...` (kể cả `/platform/login`) → `platform`, còn lại → `app`. */
export function currentAccessRealm(): AccessRealm {
  if (typeof window === 'undefined') return 'app'
  return shellFromPathname(window.location.pathname) === 'platform' ? 'platform' : 'app'
}

/** Claim `realm` trong payload JWT. Token không đọc được hoặc không có claim thì `null`. */
export function readTokenRealmClaim(token: string): AccessRealm | null {
  const part = token.split('.')[1]
  if (!part) return null
  try {
    const padded = part.replace(/-/g, '+').replace(/_/g, '/')
    const payload = JSON.parse(atob(padded)) as { realm?: string }
    const realm = payload.realm?.trim().toLowerCase()
    if (realm === 'app' || realm === 'platform') return realm
    return null
  } catch {
    return null
  }
}
