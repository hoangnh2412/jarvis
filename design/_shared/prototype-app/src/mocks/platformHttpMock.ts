import MockAdapter from 'axios-mock-adapter'
import { platformHttp } from '@platform/core'

/**
 * Prototype: không có backend thật. Gắn `axios-mock-adapter` vào CHÍNH axios instance mà
 * Tenant, Org và OrgStructure dùng chung (`platformHttp` export từ `@platform/core`) — nhờ vậy mọi
 * page của kit chạy đúng đường mặc định (gọi API thật như production), không cần controlled props.
 *
 * State nằm trong bộ nhớ (module-level), reset khi F5 — đủ để demo tạo/sửa/khoá trong một phiên.
 */

let uidCounter = 1000
function uid(prefix: string): string {
  uidCounter += 1
  return `${prefix}-${uidCounter.toString(36)}`
}

// ---------------------------------------------------------------------------
// Tenant
// ---------------------------------------------------------------------------

type LockLevel = 'none' | 'write' | 'readWrite'

type MockTenant = {
  id: string
  code: string
  name: string
  lockLevel: LockLevel
  effectiveLockLevel: LockLevel
  parentId: string | null
}

const tenants: MockTenant[] = [
  { id: 't-acme', code: 'acme', name: 'ACME Corporation', lockLevel: 'none', effectiveLockLevel: 'none', parentId: null },
  { id: 't-acme-hn', code: 'acme-hn', name: 'ACME Hà Nội', lockLevel: 'none', effectiveLockLevel: 'none', parentId: 't-acme' },
  { id: 't-acme-hcm', code: 'acme-hcm', name: 'ACME Hồ Chí Minh', lockLevel: 'write', effectiveLockLevel: 'write', parentId: 't-acme' },
  { id: 't-bigcorp', code: 'bigcorp', name: 'Big Corporation', lockLevel: 'none', effectiveLockLevel: 'none', parentId: null },
  { id: 't-bigcorp-dl', code: 'bigcorp-dl', name: 'BigCorp Đà Lạt', lockLevel: 'none', effectiveLockLevel: 'readWrite', parentId: 't-bigcorp' },
  { id: 't-nova', code: 'nova', name: 'Nova Tech', lockLevel: 'none', effectiveLockLevel: 'none', parentId: null },
]

function effectiveTenantLock(tenant: MockTenant): LockLevel {
  const rank: Record<LockLevel, number> = { none: 0, write: 1, readWrite: 2 }
  let level = tenant.lockLevel
  let current = tenant
  while (current.parentId) {
    const parent = tenants.find((t) => t.id === current.parentId)
    if (!parent) break
    if (rank[parent.lockLevel] > rank[level]) level = parent.lockLevel
    current = parent
  }
  return level
}

function recomputeEffectiveTenantLocks() {
  for (const t of tenants) t.effectiveLockLevel = effectiveTenantLock(t)
}

// ---------------------------------------------------------------------------
// Org
// ---------------------------------------------------------------------------

type MockOrg = {
  id: string
  tenantId: string
  code: string
  name: string
  lockLevel: LockLevel
  effectiveLockLevel: LockLevel
  parentId: string | null
}

const orgs: MockOrg[] = [
  { id: 'o-acme-hq', tenantId: 't-acme', code: 'acme-hq', name: 'ACME Trụ sở chính', lockLevel: 'none', effectiveLockLevel: 'none', parentId: null },
  { id: 'o-acme-factory', tenantId: 't-acme', code: 'acme-factory', name: 'ACME Nhà máy', lockLevel: 'none', effectiveLockLevel: 'none', parentId: 'o-acme-hq' },
  { id: 'o-acme-sales', tenantId: 't-acme', code: 'acme-sales', name: 'ACME Kinh doanh', lockLevel: 'write', effectiveLockLevel: 'write', parentId: 'o-acme-hq' },
  { id: 'o-big-main', tenantId: 't-bigcorp', code: 'big-main', name: 'Big Corp Chính', lockLevel: 'none', effectiveLockLevel: 'readWrite', parentId: null },
  { id: 'o-nova-hq', tenantId: 't-nova', code: 'nova-hq', name: 'Nova Trụ sở', lockLevel: 'none', effectiveLockLevel: 'none', parentId: null },
]

function effectiveOrgLock(org: MockOrg): LockLevel {
  const rank: Record<LockLevel, number> = { none: 0, write: 1, readWrite: 2 }
  let level = org.lockLevel
  const ownerTenant = tenants.find((t) => t.id === org.tenantId)
  if (ownerTenant && rank[effectiveTenantLock(ownerTenant)] > rank[level]) {
    level = effectiveTenantLock(ownerTenant)
  }
  let current = org
  while (current.parentId) {
    const parent = orgs.find((o) => o.id === current.parentId)
    if (!parent) break
    if (rank[parent.lockLevel] > rank[level]) level = parent.lockLevel
    current = parent
  }
  return level
}

function recomputeEffectiveOrgLocks() {
  for (const o of orgs) o.effectiveLockLevel = effectiveOrgLock(o)
}

recomputeEffectiveTenantLocks()
recomputeEffectiveOrgLocks()

const orgProfiles = new Map<string, { address: string; phone: string; fax: string; email: string; website: string; logoUrl: string; representative: string; representativeTitle: string; bankAccount: string; bankName: string; province: string; paymentCode: string; legalRepPhone: string; legalRepDob: string; legalRepPassport: string; identityCard: string; useIdentityCard: boolean; legalRepGender: number | null }>()

const DEMO_WORKING_ORG = orgs[0]

// ---------------------------------------------------------------------------
// Org Structure
// ---------------------------------------------------------------------------

type MockUnit = {
  id: string
  orgId: string
  parentId: string | null
  code: string
  name: string
  unitType: string
  sortOrder: number
  isActive: boolean
  businessProfileId: string | null
  path: string
}

const unitTypes = [
  { id: 'ut-group', code: 'Group', name: 'Tập đoàn', icon: 'layers', sortOrder: 0 },
  { id: 'ut-company', code: 'Company', name: 'Công ty', icon: 'building-2', sortOrder: 1 },
  { id: 'ut-department', code: 'Department', name: 'Phòng ban', icon: 'users', sortOrder: 2 },
  { id: 'ut-section', code: 'Section', name: 'Bộ phận', icon: 'user', sortOrder: 3 },
]

const legalEntities: Array<{
  id: string
  code: string
  name: string
  taxCode: string | null
  isActive: boolean
  profile?: Record<string, unknown>
}> = [
  {
    id: 'le-1',
    code: '0101234567',
    name: 'Công ty TNHH ACME Hà Nội',
    taxCode: '0101234567',
    isActive: true,
    profile: { address: '123 Láng Hạ', province: 'Hà Nội', bankAccount: '', bankName: '', useIdentityCard: false, legalRepGender: 1 },
  },
  {
    id: 'le-2',
    code: '0309876543',
    name: 'Công ty TNHH ACME HCM',
    taxCode: '0309876543',
    isActive: false,
    profile: { address: '456 Nguyễn Huệ', province: 'Hồ Chí Minh', bankAccount: '', bankName: '', useIdentityCard: false, legalRepGender: 1 },
  },
]

const units: MockUnit[] = [
  { id: 'u-grp', orgId: DEMO_WORKING_ORG.id, parentId: null, code: 'GRP', name: 'ACME Group', unitType: 'Group', sortOrder: 0, isActive: true, businessProfileId: null, path: '/u-grp' },
  { id: 'u-co-hn', orgId: DEMO_WORKING_ORG.id, parentId: 'u-grp', code: 'CO-HN', name: 'Công ty Hà Nội', unitType: 'Company', sortOrder: 0, isActive: true, businessProfileId: 'le-1', path: '/u-grp/u-co-hn' },
  { id: 'u-dept-sale', orgId: DEMO_WORKING_ORG.id, parentId: 'u-co-hn', code: 'DEPT-SALE', name: 'Phòng Kinh doanh', unitType: 'Department', sortOrder: 0, isActive: true, businessProfileId: null, path: '/u-grp/u-co-hn/u-dept-sale' },
  { id: 'u-dept-hr', orgId: DEMO_WORKING_ORG.id, parentId: 'u-co-hn', code: 'DEPT-HR', name: 'Phòng Nhân sự', unitType: 'Department', sortOrder: 1, isActive: true, businessProfileId: null, path: '/u-grp/u-co-hn/u-dept-hr' },
  { id: 'u-sec-sale-n', orgId: DEMO_WORKING_ORG.id, parentId: 'u-dept-sale', code: 'SEC-SALE-N', name: 'Tổ Bán hàng miền Bắc', unitType: 'Section', sortOrder: 0, isActive: true, businessProfileId: null, path: '/u-grp/u-co-hn/u-dept-sale/u-sec-sale-n' },
  { id: 'u-co-hcm', orgId: DEMO_WORKING_ORG.id, parentId: 'u-grp', code: 'CO-HCM', name: 'Công ty Hồ Chí Minh', unitType: 'Company', sortOrder: 1, isActive: false, businessProfileId: 'le-2', path: '/u-grp/u-co-hcm' },
]

const jobPositions = [
  { id: 'jp-head', code: 'HEAD', name: 'Trưởng phòng', sortOrder: 0 },
  { id: 'jp-staff', code: 'STAFF', name: 'Nhân viên', sortOrder: 1 },
]
const jobGrades = [
  { id: 'jg-5', code: 'G5', name: 'Bậc 5', sortOrder: 0 },
  { id: 'jg-2', code: 'G2', name: 'Bậc 2', sortOrder: 1 },
]
const jobTitles = [
  { id: 'jt-sale-director', code: 'SALE-DIR', name: 'Giám đốc kinh doanh' },
]

type MockMember = {
  id: string
  unitId: string
  userId: string
  userName: string
  displayName: string | null
  jobPositionId: string
  jobGradeId: string
  jobTitleId: string | null
  isActive: boolean
}

const members: MockMember[] = [
  { id: 'm-1', unitId: 'u-dept-sale', userId: 'u1', userName: 'nguyenvana', displayName: 'Nguyễn Văn A', jobPositionId: 'jp-head', jobGradeId: 'jg-5', jobTitleId: 'jt-sale-director', isActive: true },
  { id: 'm-2', unitId: 'u-dept-sale', userId: 'u2', userName: 'tranthib', displayName: 'Trần Thị B', jobPositionId: 'jp-staff', jobGradeId: 'jg-2', jobTitleId: null, isActive: true },
]

function enrichMember(m: MockMember) {
  const pos = jobPositions.find((p) => p.id === m.jobPositionId)
  const grade = jobGrades.find((g) => g.id === m.jobGradeId)
  const title = jobTitles.find((t) => t.id === m.jobTitleId)
  return {
    id: m.id,
    userId: m.userId,
    userName: m.userName,
    displayName: m.displayName,
    jobPositionId: m.jobPositionId,
    jobPositionCode: pos?.code ?? '',
    jobPositionName: pos?.name ?? '',
    jobGradeId: m.jobGradeId,
    jobGradeCode: grade?.code ?? '',
    jobGradeName: grade?.name ?? '',
    jobTitleId: m.jobTitleId,
    jobTitleCode: title?.code ?? null,
    jobTitleName: title?.name ?? null,
    isActive: m.isActive,
  }
}

const TEMPLATES: Record<string, { code: string; name: string; unitType: string; parentCode: string | null }[]> = {
  'simple-company': [
    { code: 'ROOT', name: '{root}', unitType: 'Company', parentCode: null },
    { code: 'SALE', name: 'Phòng Kinh doanh', unitType: 'Department', parentCode: 'ROOT' },
    { code: 'ACC', name: 'Phòng Kế toán', unitType: 'Department', parentCode: 'ROOT' },
    { code: 'HR', name: 'Phòng Nhân sự', unitType: 'Department', parentCode: 'ROOT' },
  ],
  corporation: [
    { code: 'ROOT', name: '{root}', unitType: 'Company', parentCode: null },
    { code: 'BLOCK-BIZ', name: 'Khối Kinh doanh', unitType: 'Department', parentCode: 'ROOT' },
    { code: 'BLOCK-OPS', name: 'Khối Vận hành', unitType: 'Department', parentCode: 'ROOT' },
    { code: 'SALE', name: 'Phòng Kinh doanh', unitType: 'Section', parentCode: 'BLOCK-BIZ' },
    { code: 'MKT', name: 'Phòng Marketing', unitType: 'Section', parentCode: 'BLOCK-BIZ' },
  ],
  'holding-group': [
    { code: 'ROOT', name: '{root}', unitType: 'Group', parentCode: null },
    { code: 'CO-1', name: 'Công ty thành viên 1', unitType: 'Company', parentCode: 'ROOT' },
    { code: 'CO-2', name: 'Công ty thành viên 2', unitType: 'Company', parentCode: 'ROOT' },
  ],
}

// ---------------------------------------------------------------------------
// Adapter wiring
// ---------------------------------------------------------------------------

export function installPlatformHttpMock() {
  const mock = new MockAdapter(platformHttp, { delayResponse: 250, onNoMatch: 'passthrough' })

  // --- Tenant ------------------------------------------------------------
  // Một endpoint, hai người gọi: `TenantListPage` luôn gửi `page`/`size` (kết quả phân trang);
  // `callListOrgTenantCatalog` (chọn tenant chủ khi tạo Org) gọi KHÔNG params, cần mảng trần.
  mock.onGet('v1/platform/tenants').reply((config) => {
    const params = (config.params ?? {}) as { search?: string; lockLevel?: LockLevel; page?: number; size?: number }
    let list = [...tenants]
    if (params.search) {
      const needle = params.search.toLowerCase()
      list = list.filter((t) => t.code.includes(needle) || t.name.toLowerCase().includes(needle))
    }
    if (params.lockLevel) list = list.filter((t) => t.lockLevel === params.lockLevel)
    if (params.page == null) {
      return [200, { data: list }]
    }
    const page = params.page
    const size = params.size ?? 10
    const total = list.length
    const items = list.slice((page - 1) * size, (page - 1) * size + size)
    return [200, { data: { items, total, page, size } }]
  })

  mock.onGet(/^v1\/platform\/tenants\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const tenant = tenants.find((t) => t.id === id)
    if (!tenant) return [404, { error: { message: 'Không tìm thấy tenant.' } }]
    return [200, { data: tenant }]
  })

  mock.onPost('v1/platform/tenants').reply((config) => {
    const body = JSON.parse(config.data as string) as { code: string; name: string; parentId?: string | null }
    if (tenants.some((t) => t.code === body.code)) {
      return [409, { error: { message: `Mã tenant "${body.code}" đã tồn tại.` } }]
    }
    if (body.parentId) {
      const parent = tenants.find((t) => t.id === body.parentId)
      if (parent && parent.lockLevel !== 'none') {
        return [409, { error: { message: 'Tenant cha đang khoá, không thể tạo tenant con.' } }]
      }
    }
    const created: MockTenant = {
      id: uid('t'),
      code: body.code,
      name: body.name,
      lockLevel: 'none',
      effectiveLockLevel: 'none',
      parentId: body.parentId ?? null,
    }
    tenants.push(created)
    recomputeEffectiveTenantLocks()
    return [201, { data: created }]
  })

  mock.onPut(/^v1\/platform\/tenants\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const tenant = tenants.find((t) => t.id === id)
    if (!tenant) return [404, { error: { message: 'Không tìm thấy tenant.' } }]
    const body = JSON.parse(config.data as string) as { code: string; name: string }
    tenant.name = body.name
    return [200, { data: tenant }]
  })

  mock.onPatch(/^v1\/platform\/tenants\/[\w-]+\/lock$/).reply((config) => {
    const id = config.url!.split('/')[2]
    const tenant = tenants.find((t) => t.id === id)
    if (!tenant) return [404, { error: { message: 'Không tìm thấy tenant.' } }]
    const body = JSON.parse(config.data as string) as { level: LockLevel }
    tenant.lockLevel = body.level
    recomputeEffectiveTenantLocks()
    recomputeEffectiveOrgLocks()
    return [200, { data: tenant }]
  })

  // --- Org -----------------------------------------------------------------
  function listOrgs(surface: 'platform' | 'app', params: { search?: string; lockLevel?: LockLevel; tenantId?: string }) {
    let list = orgs.filter((o) => (surface === 'app' ? o.tenantId === DEMO_WORKING_ORG.tenantId : true))
    if (params.search) {
      const needle = params.search.toLowerCase()
      list = list.filter((o) => o.code.includes(needle) || o.name.toLowerCase().includes(needle))
    }
    if (params.lockLevel) list = list.filter((o) => o.lockLevel === params.lockLevel)
    if (surface === 'platform' && params.tenantId) list = list.filter((o) => o.tenantId === params.tenantId)
    return list
  }
  mock.onGet('v1/platform/orgs').reply((config) => [200, { data: listOrgs('platform', config.params ?? {}) }])
  mock.onGet('v1/app/orgs').reply((config) => [200, { data: listOrgs('app', config.params ?? {}) }])

  function createOrg(
    surface: 'platform' | 'app',
    body: { code: string; name: string; tenantId?: string; parentId?: string | null },
  ): [number, unknown] {
    const tenantId = surface === 'app' ? DEMO_WORKING_ORG.tenantId : body.tenantId
    if (!tenantId) return [400, { error: { message: 'Thiếu tenant chủ.' } }]
    if (orgs.some((o) => o.code === body.code)) {
      return [409, { error: { message: `Mã org "${body.code}" đã tồn tại.` } }]
    }
    const tenant = tenants.find((t) => t.id === tenantId)
    if (tenant && tenant.lockLevel !== 'none') {
      return [409, { error: { message: 'Tenant đang khoá, không thể tạo tổ chức.' } }]
    }
    if (body.parentId) {
      const parent = orgs.find((o) => o.id === body.parentId)
      if (!parent || parent.tenantId !== tenantId) {
        return [400, { error: { message: 'Org cha phải cùng tenant.' } }]
      }
    }
    const created: MockOrg = {
      id: uid('o'),
      tenantId,
      code: body.code,
      name: body.name,
      lockLevel: 'none',
      effectiveLockLevel: 'none',
      parentId: body.parentId ?? null,
    }
    orgs.push(created)
    recomputeEffectiveOrgLocks()
    return [201, { data: created }]
  }
  mock.onPost('v1/platform/orgs').reply((config) => createOrg('platform', JSON.parse(config.data as string)))
  mock.onPost('v1/app/orgs').reply((config) => createOrg('app', JSON.parse(config.data as string)))

  function updateOrg(config: { url?: string; data?: string }): [number, unknown] {
    const id = config.url!.split('/').filter(Boolean).pop()
    const org = orgs.find((o) => o.id === id)
    if (!org) return [404, { error: { message: 'Không tìm thấy tổ chức.' } }]
    const body = JSON.parse(config.data as string) as { code: string; name: string }
    org.name = body.name
    return [200, { data: org }]
  }
  mock.onPut(/^v1\/platform\/orgs\/[\w-]+$/).reply(updateOrg)
  mock.onPut(/^v1\/app\/orgs\/[\w-]+$/).reply(updateOrg)

  function lockOrg(config: { url?: string; data?: string }): [number, unknown] {
    const id = config.url!.split('/')[2]
    const org = orgs.find((o) => o.id === id)
    if (!org) return [404, { error: { message: 'Không tìm thấy tổ chức.' } }]
    const body = JSON.parse(config.data as string) as { level: LockLevel }
    org.lockLevel = body.level
    recomputeEffectiveOrgLocks()
    return [200, { data: org }]
  }
  mock.onPatch(/^v1\/platform\/orgs\/[\w-]+\/lock$/).reply(lockOrg)
  mock.onPatch(/^v1\/app\/orgs\/[\w-]+\/lock$/).reply(lockOrg)

  // --- Org profile -----------------------------------------------------------
  mock.onGet('v1/app/org-profile').reply(() => {
    const core = orgProfiles.get(DEMO_WORKING_ORG.id)
    return [
      200,
      {
        data: {
          org: { id: DEMO_WORKING_ORG.id, code: DEMO_WORKING_ORG.code, name: DEMO_WORKING_ORG.name },
          core: core ?? null,
          extensions: {},
        },
      },
    ]
  })
  mock.onPut('v1/app/org-profile').reply((config) => {
    const body = JSON.parse(config.data as string) as { core: Record<string, unknown>; extensions?: Record<string, unknown> }
    orgProfiles.set(DEMO_WORKING_ORG.id, body.core as never)
    return [
      200,
      {
        data: {
          org: { id: DEMO_WORKING_ORG.id, code: DEMO_WORKING_ORG.code, name: DEMO_WORKING_ORG.name },
          core: body.core,
          extensions: body.extensions ?? {},
        },
      },
    ]
  })

  // --- Org structure -----------------------------------------------------
  mock.onGet('v1/org-structure/abac-filter').reply(200, { filterAbacByOrgStructure: false })

  mock.onGet('v1/org-structure/units').reply(200, units)
  mock.onPost('v1/org-structure/units').reply((config) => {
    const body = JSON.parse(config.data as string) as {
      code: string
      name: string
      unitType: string
      parentId?: string | null
      businessProfileId?: string | null
      sortOrder?: number
    }
    if (units.some((u) => u.code === body.code)) {
      return [409, { error: { message: `Mã đơn vị "${body.code}" đã tồn tại.` } }]
    }
    const parent = body.parentId ? units.find((u) => u.id === body.parentId) : null
    const created: MockUnit = {
      id: uid('u'),
      orgId: DEMO_WORKING_ORG.id,
      parentId: body.parentId ?? null,
      code: body.code,
      name: body.name,
      unitType: body.unitType,
      sortOrder: body.sortOrder ?? 0,
      isActive: true,
      businessProfileId: body.businessProfileId ?? null,
      path: parent ? `${parent.path}/${uid('u')}` : `/${uid('u')}`,
    }
    units.push(created)
    return [201, created]
  })
  mock.onPut(/^v1\/org-structure\/units\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const unit = units.find((u) => u.id === id)
    if (!unit) return [404, { error: { message: 'Không tìm thấy đơn vị.' } }]
    const body = JSON.parse(config.data as string) as {
      code: string
      name: string
      unitType: string
      businessProfileId?: string | null
      sortOrder?: number
    }
    unit.name = body.name
    unit.unitType = body.unitType
    unit.businessProfileId = body.businessProfileId ?? null
    unit.sortOrder = body.sortOrder ?? unit.sortOrder
    return [200, unit]
  })
  mock.onPut(/^v1\/org-structure\/units\/[\w-]+\/parent$/).reply((config) => {
    const id = config.url!.split('/')[2]
    const unit = units.find((u) => u.id === id)
    if (!unit) return [404, { error: { message: 'Không tìm thấy đơn vị.' } }]
    const body = JSON.parse(config.data as string) as { parentId: string | null }
    if (body.parentId === id) return [400, { error: { message: 'Không thể chọn chính nó làm cha.' } }]
    let probe = body.parentId
    while (probe) {
      if (probe === id) return [400, { error: { message: 'Thao tác tạo vòng lặp trong cây.' } }]
      probe = units.find((u) => u.id === probe)?.parentId ?? null
    }
    unit.parentId = body.parentId
    return [200, unit]
  })
  mock.onPatch(/^v1\/org-structure\/units\/[\w-]+\/active$/).reply((config) => {
    const id = config.url!.split('/')[2]
    const unit = units.find((u) => u.id === id)
    if (!unit) return [404, { error: { message: 'Không tìm thấy đơn vị.' } }]
    const body = JSON.parse(config.data as string) as { isActive: boolean }
    if (!body.isActive) {
      const hasActiveChildren = units.some((u) => u.parentId === unit.id && u.isActive)
      if (hasActiveChildren) {
        return [409, { error: { message: 'Đơn vị còn đơn vị con đang hoạt động.' } }]
      }
    } else if (unit.parentId) {
      const parent = units.find((u) => u.id === unit.parentId)
      if (parent && !parent.isActive) {
        return [409, { error: { message: 'Đơn vị cha đang vô hiệu hoá.' } }]
      }
    }
    unit.isActive = body.isActive
    return [200, unit]
  })

  mock.onGet('v1/org-structure/unit-types').reply(200, unitTypes)
  mock.onPost('v1/org-structure/unit-types').reply((config) => {
    const body = JSON.parse(config.data as string) as { code: string; name: string; icon: string }
    const created = { id: uid('ut'), ...body, sortOrder: unitTypes.length }
    unitTypes.push(created)
    return [201, created]
  })
  mock.onPut(/^v1\/org-structure\/unit-types\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const item = unitTypes.find((u) => u.id === id)
    if (!item) return [404, { error: { message: 'Không tìm thấy loại đơn vị.' } }]
    Object.assign(item, JSON.parse(config.data as string))
    return [200, item]
  })
  mock.onDelete(/^v1\/org-structure\/unit-types\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const idx = unitTypes.findIndex((u) => u.id === id)
    if (idx >= 0) unitTypes.splice(idx, 1)
    return [204]
  })

  mock.onGet('v1/org-structure/legal-entities').reply(200, legalEntities)
  mock.onPost('v1/org-structure/legal-entities').reply((config) => {
    const body = JSON.parse(config.data as string) as { code: string; name: string; taxCode?: string; profile?: Record<string, unknown> }
    if (legalEntities.some((l) => l.code === body.code)) {
      return [409, { error: { message: `Mã số thuế "${body.code}" đã tồn tại.` } }]
    }
    const created = { id: uid('le'), code: body.code, name: body.name, taxCode: body.taxCode ?? null, isActive: true, profile: body.profile }
    legalEntities.push(created)
    return [201, created]
  })
  mock.onPut(/^v1\/org-structure\/legal-entities\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const item = legalEntities.find((l) => l.id === id)
    if (!item) return [404, { error: { message: 'Không tìm thấy pháp nhân.' } }]
    const body = JSON.parse(config.data as string) as { code: string; name: string; taxCode?: string; profile?: Record<string, unknown> }
    item.code = body.code
    item.name = body.name
    item.taxCode = body.taxCode ?? null
    item.profile = body.profile
    return [200, item]
  })
  mock.onPatch(/^v1\/org-structure\/legal-entities\/[\w-]+\/active$/).reply((config) => {
    const id = config.url!.split('/')[2]
    const item = legalEntities.find((l) => l.id === id)
    if (!item) return [404, { error: { message: 'Không tìm thấy pháp nhân.' } }]
    const body = JSON.parse(config.data as string) as { isActive: boolean }
    if (!body.isActive && units.some((u) => u.businessProfileId === id && u.isActive)) {
      return [409, { error: { message: 'Còn đơn vị đang gắn pháp nhân này.' } }]
    }
    item.isActive = body.isActive
    return [200, item]
  })

  mock.onGet('v1/org-structure/job-positions').reply(200, jobPositions)
  mock.onGet('v1/org-structure/job-grades').reply(200, jobGrades)
  mock.onGet('v1/org-structure/job-titles').reply(200, jobTitles)

  mock.onGet('v1/org-structure/units/member-summary').reply(() => {
    const summary = units.map((u) => ({
      organizationalUnitId: u.id,
      activeCount: members.filter((m) => m.unitId === u.id && m.isActive).length,
      totalCount: members.filter((m) => m.unitId === u.id).length,
    }))
    return [200, summary]
  })

  mock.onGet(/^v1\/org-structure\/units\/[\w-]+\/members$/).reply((config) => {
    const unitId = config.url!.split('/')[2]
    return [200, members.filter((m) => m.unitId === unitId).map(enrichMember)]
  })
  mock.onPost(/^v1\/org-structure\/units\/[\w-]+\/members$/).reply((config) => {
    const unitId = config.url!.split('/')[2]
    const body = JSON.parse(config.data as string) as { userId: string; jobPositionId: string; jobGradeId: string; jobTitleId?: string | null }
    const created: MockMember = {
      id: uid('m'),
      unitId,
      userId: body.userId,
      userName: body.userId,
      displayName: null,
      jobPositionId: body.jobPositionId,
      jobGradeId: body.jobGradeId,
      jobTitleId: body.jobTitleId ?? null,
      isActive: true,
    }
    members.push(created)
    return [201, enrichMember(created)]
  })
  mock.onPut(/^v1\/org-structure\/unit-members\/[\w-]+$/).reply((config) => {
    const id = config.url!.split('/').pop()
    const member = members.find((m) => m.id === id)
    if (!member) return [404, { error: { message: 'Không tìm thấy thành viên.' } }]
    const body = JSON.parse(config.data as string) as { jobPositionId: string; jobGradeId: string; jobTitleId?: string | null }
    member.jobPositionId = body.jobPositionId
    member.jobGradeId = body.jobGradeId
    member.jobTitleId = body.jobTitleId ?? null
    return [200, enrichMember(member)]
  })
  mock.onPatch(/^v1\/org-structure\/unit-members\/[\w-]+\/active$/).reply((config) => {
    const id = config.url!.split('/')[2]
    const member = members.find((m) => m.id === id)
    if (!member) return [404, { error: { message: 'Không tìm thấy thành viên.' } }]
    const body = JSON.parse(config.data as string) as { isActive: boolean }
    member.isActive = body.isActive
    return [200, enrichMember(member)]
  })

  mock.onGet(/^v1\/org-structure\/templates\/[\w-]+\/preview$/).reply((config) => {
    const code = config.url!.split('/')[2]
    const rootName = (config.params as { rootName?: string } | undefined)?.rootName ?? 'Gốc mới'
    const nodes = (TEMPLATES[code] ?? []).map((n) => ({
      ...n,
      name: n.name.replace('{root}', rootName),
      path: n.parentCode ? `/${n.parentCode}/${n.code}` : `/${n.code}`,
    }))
    return [200, { nodes }]
  })
  mock.onPost('v1/org-structure/templates/apply').reply((config) => {
    const body = JSON.parse(config.data as string) as {
      templateCode: string
      rootName: string
      nodes: { code: string; name: string; unitType: string; parentCode: string | null }[]
    }
    const codeToId = new Map<string, string>()
    const created: MockUnit[] = []
    for (const node of body.nodes) {
      const id = uid('u')
      codeToId.set(node.code, id)
      const parentId = node.parentCode ? (codeToId.get(node.parentCode) ?? null) : null
      const parent = parentId ? created.find((u) => u.id === parentId) : null
      const unit: MockUnit = {
        id,
        orgId: DEMO_WORKING_ORG.id,
        parentId,
        code: `${node.code}-${id}`,
        name: node.name,
        unitType: node.unitType,
        sortOrder: 0,
        isActive: true,
        businessProfileId: null,
        path: parent ? `${parent.path}/${id}` : `/${id}`,
      }
      created.push(unit)
      units.push(unit)
    }
    return [200, created]
  })

  return mock
}
