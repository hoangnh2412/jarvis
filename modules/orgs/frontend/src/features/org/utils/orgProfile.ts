import type { OrgProfile, OrgProfileCore } from '../types'

/** Hồ sơ trống — backend để null các trường chưa nhập; UI dùng chuỗi rỗng. */
export const emptyOrgProfileCore: OrgProfileCore = {
  address: '',
  phone: '',
  fax: '',
  email: '',
  website: '',
  logoUrl: '',
  representative: '',
  representativeTitle: '',
  bankAccount: '',
  bankName: '',
  province: '',
  paymentCode: '',
  legalRepPhone: '',
  legalRepDob: '',
  legalRepPassport: '',
  identityCard: '',
  useIdentityCard: false,
  legalRepGender: null,
}

function text(value: unknown): string {
  return typeof value === 'string' ? value : ''
}

function record(value: unknown): Record<string, unknown> {
  return value && typeof value === 'object' && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {}
}

/** Map body `GET/PUT /app/org-profile` (camelCase) sang kiểu UI. */
export function toOrgProfile(body: unknown): OrgProfile {
  const raw = record(body)
  const org = record(raw.org)
  const core = record(raw.core)
  const extensionsRaw = record(raw.extensions)
  const extensions: OrgProfile['extensions'] = {}
  for (const [key, value] of Object.entries(extensionsRaw)) {
    extensions[key] = record(value)
  }
  const gender = core.legalRepGender

  return {
    org: {
      id: text(org.id),
      code: text(org.code),
      name: text(org.name),
    },
    core: {
      address: text(core.address),
      phone: text(core.phone),
      fax: text(core.fax),
      email: text(core.email),
      website: text(core.website),
      logoUrl: text(core.logoUrl),
      representative: text(core.representative),
      representativeTitle: text(core.representativeTitle),
      bankAccount: text(core.bankAccount),
      bankName: text(core.bankName),
      province: text(core.province),
      paymentCode: text(core.paymentCode),
      legalRepPhone: text(core.legalRepPhone),
      legalRepDob: text(core.legalRepDob),
      legalRepPassport: text(core.legalRepPassport),
      identityCard: text(core.identityCard),
      useIdentityCard: core.useIdentityCard === true,
      legalRepGender: typeof gender === 'number' ? gender : null,
    },
    extensions,
  }
}
