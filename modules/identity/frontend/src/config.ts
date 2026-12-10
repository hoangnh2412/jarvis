export type IdentityCompanyProfile = {
  id?: string
  name: string
  taxCode: string
  address: string
  tel?: string
  email?: string
  delegate?: string
  position?: string
  cityName?: string
  province?: string
  taxAuthorityName?: string
  identityCard?: string
  useIdentityCard?: boolean
}

/** Realm của phiên: `app` (cổng nghiệp vụ, user trên TenantDB) hoặc `platform` (cổng nền tảng, user Master). */
export type IdentityRealm = 'app' | 'platform'

export type IdentityConfig = {
  /** Khóa localStorage giữ access token của từng realm. Mặc định `jarvis.{realm}.access_token`. */
  tokenStorageKey?: (realm: IdentityRealm) => string
  /** Tiền tố khóa phiên (user/company/tenant/permissions) của từng realm. Mặc định `jarvis.{realm}.`. */
  sessionStoragePrefix?: (realm: IdentityRealm) => string
  /** Host nạp hồ sơ đơn vị sau đăng nhập (ánh xạ DTO của host về khuôn chung). */
  loadCompanyProfile?: () => Promise<IdentityCompanyProfile>
  /** Host đồng bộ phạm vi mặc định sau đăng nhập (bỏ qua lỗi phía host). */
  ensureDefaultScope?: () => Promise<void>
  /** Host ghi nhớ tenant/org đã chọn ở form đăng nhập cho các request sau. */
  rememberScope?: (tenantId: string, orgId: string, tenantName?: string) => void
  /** Host dọn phạm vi đã lưu khi đăng xuất. */
  clearScope?: () => void
  /** Header phạm vi host gắn vào request của package (tenant/org đang làm việc). */
  getScopeHeaders?: () => Record<string, string>
  /** Kiểm tra tiền lệ trước request có phạm vi (host có thể chặn khi chưa chọn đơn vị). */
  beforeRequest?: (url: string) => Promise<void>
  /** Đường dẫn đăng nhập khi phiên hết hạn. Mặc định `/app/login`. */
  loginPath?: string
  /** Khóa localStorage giữ refresh token của từng realm (khi API trả về). Mặc định `jarvis.{realm}.refresh_token`. */
  refreshTokenStorageKey?: (realm: IdentityRealm) => string
  /**
   * Realm của trang đang mở — chọn bộ khóa để đọc phiên. Hai realm giữ phiên riêng, không đè nhau.
   * Mặc định: đường dẫn `/platform` hoặc `/platform/…` → `platform`, còn lại → `app`.
   */
  getRealm?: () => IdentityRealm
}

function realmFromLocation(): IdentityRealm {
  if (typeof window === 'undefined') return 'app'
  const path = window.location.pathname
  return path === '/platform' || path.startsWith('/platform/') ? 'platform' : 'app'
}

const DEFAULT_CONFIG: Required<Omit<IdentityConfig, 'loadCompanyProfile' | 'ensureDefaultScope' | 'rememberScope' | 'clearScope' | 'getScopeHeaders' | 'beforeRequest'>> = {
  tokenStorageKey: (realm) => `jarvis.${realm}.access_token`,
  sessionStoragePrefix: (realm) => `jarvis.${realm}.`,
  loginPath: '/app/login',
  refreshTokenStorageKey: (realm) => `jarvis.${realm}.refresh_token`,
  getRealm: realmFromLocation,
}

let current: IdentityConfig = {}

export function configureIdentity(config: IdentityConfig): void {
  current = { ...config }
}

export function getIdentityConfig(): IdentityConfig & typeof DEFAULT_CONFIG {
  return { ...DEFAULT_CONFIG, ...current }
}

/** Realm của trang đang mở theo cấu hình host. */
export function getIdentityRealm(): IdentityRealm {
  return getIdentityConfig().getRealm()
}

/** Gốc API quản trị theo realm: `/api/v1/app` hoặc `/api/v1/platform` (ADR 2026-11-19 D1). */
export function identityAdminApiBase(realm: IdentityRealm = getIdentityRealm()): string {
  return `/api/v1/${realm}`
}

export function accessTokenStorageKey(realm: IdentityRealm = getIdentityRealm()): string {
  return getIdentityConfig().tokenStorageKey(realm)
}

export function refreshTokenStorageKey(realm: IdentityRealm = getIdentityRealm()): string {
  return getIdentityConfig().refreshTokenStorageKey(realm)
}

/** Khóa phiên của `realm` — mặc định realm của trang đang mở. */
export function sessionKey(name: string, realm: IdentityRealm = getIdentityRealm()): string {
  return `${getIdentityConfig().sessionStoragePrefix(realm)}${name}`
}
