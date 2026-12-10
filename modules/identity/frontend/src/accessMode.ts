import { accessTokenStorageKey, getIdentityRealm, type IdentityRealm } from './config'

/** Claim `access_mode` trên token App khi tenant/org của phiên bị khoá ghi (ADR 2026-11-19 realm-scope-lock). */
export const ACCESS_MODE_CLAIM = 'access_mode'
export const READONLY_ACCESS_MODE = 'readonly'

/**
 * Payload JWT (phần giữa, base64url) thành object claim. Token rỗng, sai dạng hoặc không parse được → `null`.
 * Chỉ đọc claim để hiển thị UI; server vẫn là nơi quyết định quyền ghi.
 */
export function decodeAccessTokenClaims(token: string | null | undefined): Record<string, unknown> | null {
  const part = token?.split('.')[1]
  if (!part) return null
  try {
    const base64 = part.replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4)
    const json = decodeURIComponent(
      Array.from(atob(padded), (char) => `%${char.charCodeAt(0).toString(16).padStart(2, '0')}`).join(''),
    )
    const payload: unknown = JSON.parse(json)
    if (!payload || typeof payload !== 'object' || Array.isArray(payload)) return null
    return payload as Record<string, unknown>
  } catch {
    return null
  }
}

/** Claim của token đang lưu cho `realm` — mặc định realm của trang đang mở. */
export function getAccessTokenClaims(realm: IdentityRealm = getIdentityRealm()): Record<string, unknown> | null {
  if (typeof localStorage === 'undefined') return null
  return decodeAccessTokenClaims(localStorage.getItem(accessTokenStorageKey(realm)))
}

/**
 * Phiên chỉ đọc: token App có `access_mode=readonly`. Platform không có khoá ghi theo phạm vi → luôn `false`.
 * Thiếu claim hoặc token hỏng → `false` (không chặn nhầm; backend vẫn trả 97004 nếu ghi).
 */
export function isReadOnlySession(realm: IdentityRealm = getIdentityRealm()): boolean {
  if (realm === 'platform') return false
  const mode = getAccessTokenClaims(realm)?.[ACCESS_MODE_CLAIM]
  return typeof mode === 'string' && mode.trim().toLowerCase() === READONLY_ACCESS_MODE
}
