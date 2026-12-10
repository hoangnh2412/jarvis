/**
 * Mức khoá catalog — khớp `CatalogLockLevel` backend (chuỗi camelCase trên dây).
 * ADR 2026-11-19 realm-scope-lock D4: thay `isActive`.
 */
export const ORG_LOCK_LEVEL = {
  /** Không khoá — dùng bình thường */
  none: 'none',
  /** Khoá ghi — đăng nhập được, chỉ đọc */
  write: 'write',
  /** Khoá đọc-ghi — không đăng nhập được */
  readWrite: 'readWrite',
} as const

export type OrgLockLevelValue = (typeof ORG_LOCK_LEVEL)[keyof typeof ORG_LOCK_LEVEL]

export const ORG_LOCK_LEVEL_LABEL: Record<OrgLockLevelValue, string> = {
  [ORG_LOCK_LEVEL.none]: 'Không khoá',
  [ORG_LOCK_LEVEL.write]: 'Chỉ đọc',
  [ORG_LOCK_LEVEL.readWrite]: 'Không cho đăng nhập',
}

export const ORG_LOCK_LEVEL_OPTIONS = [
  { value: ORG_LOCK_LEVEL.none, label: ORG_LOCK_LEVEL_LABEL[ORG_LOCK_LEVEL.none] },
  { value: ORG_LOCK_LEVEL.write, label: ORG_LOCK_LEVEL_LABEL[ORG_LOCK_LEVEL.write] },
  { value: ORG_LOCK_LEVEL.readWrite, label: ORG_LOCK_LEVEL_LABEL[ORG_LOCK_LEVEL.readWrite] },
] as const

/**
 * Vùng API org — lời gọi đọc phải nêu tường minh (ADR realm-scope-lock D1).
 * `platform`: `/platform/orgs` (catalog toàn hệ thống, CRUD đa tenant).
 * `app`: `/app/orgs` (org của ambient tenant — đọc + tạo/sửa/khoá cho quản trị tenant, ORG-AC-026..034).
 */
export type OrgApiSurface = 'platform' | 'app'

/** Snapshot cột chuẩn — khớp `OrgDescriptor` (camelCase JSON). */
export type Org = {
  id: string
  tenantId: string
  code: string
  name: string
  /** Mức khoá của riêng org */
  lockLevel: OrgLockLevelValue
  /** Mức khoá thật (chỉ đọc) = mức cao nhất trên chuỗi tenant gốc … tenant, org gốc … org */
  effectiveLockLevel: OrgLockLevelValue
  parentId?: string | null
}

export type ListOrgsParams = {
  search?: string
  /** Lọc theo mức khoá riêng — query `?lockLevel=` */
  lockLevel?: OrgLockLevelValue
  /** Chỉ Platform: lọc org của một tenant — query `?tenantId=` */
  tenantId?: string
}

/** Tài khoản quản trị org (`ORG_ADMIN`) — body `initialAdmin` của `POST /platform/orgs`, bắt buộc (98308 nếu thiếu). */
export type OrgInitialAdminPayload = {
  username: string
  email: string
  password: string
  displayName?: string | null
}

/** Body `POST /platform/orgs` — tenant chủ chỉ nằm trong body, phải chọn tường minh; `parentId` = org cha cùng tenant. */
export type CreateOrgPayload = {
  code: string
  name: string
  tenantId: string
  parentId?: string | null
  initialAdmin: OrgInitialAdminPayload
}

/** Body `PUT /platform/orgs/{id}` hoặc `PUT /app/orgs/{id}` — không đổi tenant chủ. */
export type UpdateOrgPayload = {
  code: string
  name: string
}

/** Body `PATCH /{platform|app}/orgs/{id}/lock` */
export type SetOrgLockPayload = {
  level: OrgLockLevelValue
}

/**
 * Body `POST /app/orgs` — tenant ambient từ JWT (ORG-AC-026), không có `tenantId` trong body.
 * `initialAdmin` bắt buộc (BR-004).
 */
export type CreateOrgAppPayload = {
  code: string
  name: string
  parentId?: string | null
  initialAdmin: OrgInitialAdminPayload
}

/** Lõi hồ sơ Org — khớp `OrgProfileContent` backend. */
export type OrgProfileCore = {
  address: string
  phone: string
  fax: string
  email: string
  website: string
  logoUrl: string
  representative: string
  representativeTitle: string
  bankAccount: string
  bankName: string
  province: string
  paymentCode: string
  legalRepPhone: string
  /** `yyyy-MM-dd`; rỗng = chưa nhập (gửi `null`) */
  legalRepDob: string
  legalRepPassport: string
  identityCard: string
  useIdentityCard: boolean
  /** 1 = Nam, 0 = Nữ, `null` = chưa chọn */
  legalRepGender: number | null
}

/**
 * Trần độ dài từng ô lõi — khớp backend `OrgProfileLimits`; vượt trần backend trả 400 mã 98704.
 * `legalRepDob` là ngày, không có trần.
 */
export const ORG_PROFILE_LIMITS: Partial<Record<keyof OrgProfileCore, number>> = {
  address: 1000,
  phone: 30,
  fax: 30,
  email: 320,
  website: 1000,
  logoUrl: 1000,
  representative: 400,
  representativeTitle: 400,
  bankAccount: 50,
  bankName: 400,
  province: 400,
  paymentCode: 50,
  legalRepPhone: 30,
  legalRepPassport: 50,
  identityCard: 50,
}

/** Một ô trong khối mở rộng của hồ sơ Org. */
export type OrgProfileExtensionField = {
  name: string
  label: string
  type?: 'text' | 'number' | 'checkbox' | 'date'
  placeholder?: string
}

/**
 * Khối mở rộng do sản phẩm đăng ký: render sau phần lõi, giá trị nạp từ `profile.extensions[key]`
 * và lưu vào `extensions[key]` của body PUT. Chỉ các key đã khai mới được gửi.
 */
export type OrgProfileExtensionSlot = {
  key: string
  title: string
  description?: string
  fields: OrgProfileExtensionField[]
}

/** Mã, tên Org của hồ sơ — chỉ đọc, đổi ở Platform (ADR realm-scope-lock D5). */
export type OrgProfileOrg = {
  id: string
  code: string
  name: string
}

/** Response `GET/PUT /app/org-profile` */
export type OrgProfile = {
  org: OrgProfileOrg
  core: OrgProfileCore
  extensions: Record<string, Record<string, unknown>>
}

/** Body `PUT /app/org-profile` — không có `orgId`: chủ hồ sơ là org trong phạm vi request. */
export type SaveOrgProfilePayload = {
  core: OrgProfileCore
  extensions: Record<string, Record<string, unknown>>
}
