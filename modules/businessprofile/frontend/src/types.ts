/** Lõi hồ sơ doanh nghiệp — khớp `BusinessProfileContent` backend. */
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
 * Trần độ dài từng ô lõi — khớp backend `BusinessProfileLimits`; vượt trần backend trả 400 mã 98704.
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

/** Một ô trong khối mở rộng của hồ sơ doanh nghiệp. */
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
