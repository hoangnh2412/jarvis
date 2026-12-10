/**
 * Mock data module Catalog (CAT)
 *
 * - 5 seed groups: JOB_TITLE, JOB_POSITION, JOB_GRADE, JOB_STEP, UNIT_TYPE
 * - JOB_POSITION hierarchy: TGĐ → GĐ → TP → PP, NV
 * - JOB_STEP inter-group: items trỏ về JOB_GRADE
 * - Org override examples: GĐ → "Giám đốc ĐH", PGĐ hidden
 * - Helper computeEffectiveItems() for effective query simulation
 * - localStorage CRUD persistence
 */

// ─── Types ──────────────────────────────────────────────────

export type Scope = 'system' | 'tenant' | 'org'

export interface CatalogGroup {
  id: string
  code: string
  name: string
  tenantId: string | null
  orgId: string | null
  parentGroupCode: string | null
  sortOrder: number
  isSystem: boolean
  metadata: Record<string, unknown> | null
  isDeleted: boolean
}

export interface CatalogItem {
  id: string
  groupCode: string
  code: string
  name: string
  tenantId: string | null
  orgId: string | null
  parentItemId: string | null
  parentInGroupItemId: string | null
  sortOrder: number
  isActive: boolean
  isHidden: boolean
  isSystem: boolean
  metadata: Record<string, unknown> | null
  isDeleted: boolean
}

export interface EffectiveItem {
  id: string
  groupCode: string
  code: string
  name: string
  parentItemId: string | null
  parentInGroupItemId: string | null
  sortOrder: number
  isActive: boolean
  isSystem: boolean
  metadata: Record<string, unknown> | null
  scope: Scope
  isOverridden: boolean
}

export interface EffectiveGroup {
  id: string
  code: string
  name: string
  parentGroupCode: string | null
  sortOrder: number
  isSystem: boolean
  metadata: Record<string, unknown> | null
  scope: Scope
  isOverridden: boolean
}

// ─── Extension / Satellite (D5, CAT-BR-031) ───────────────
// Consumer module sở hữu bảng mở rộng riêng. Prototype demo cho UNIT_TYPE (icon, color).

export interface CatalogItemExtension {
  catalogItemId: string
  icon: string
  color: string
}

/** Group nào có extension fields — mỗi group định nghĩa field schema riêng */
export const EXTENSION_GROUPS: Record<string, { label: string; fields: { key: string; label: string; type: 'icon' | 'color' | 'text' }[] }> = {
  UNIT_TYPE: {
    label: 'Loại đơn vị — Biểu tượng & Màu',
    fields: [
      { key: 'icon', label: 'Biểu tượng', type: 'icon' },
      { key: 'color', label: 'Màu', type: 'color' },
    ],
  },
  JOB_POSITION: {
    label: 'Chức vụ — Biểu tượng',
    fields: [
      { key: 'icon', label: 'Biểu tượng', type: 'icon' },
    ],
  },
}

export const ALLOWED_ICONS = [
  'building-2', 'building', 'landmark', 'map-pinned', 'git-branch', 'layers-3',
  'briefcase', 'layout-grid', 'users', 'circle', 'network', 'factory', 'store', 'warehouse',
]

export const ALLOWED_COLORS = [
  '#6366f1', '#8b5cf6', '#ec4899', '#f43f5e', '#ef4444',
  '#f97316', '#eab308', '#22c55e', '#14b8a6', '#06b6d4',
  '#3b82f6', '#64748b',
]

// ─── IDs ────────────────────────────────────────────────────

let _counter = 100
function nextId(): string {
  return `mock-${Date.now()}-${_counter++}`
}

// ─── Seed data ──────────────────────────────────────────────

const TENANT_ID = 'tenant-001'
const ORG_ID = 'org-001'

const SEED_GROUPS: CatalogGroup[] = [
  { id: 'g-job-title', code: 'JOB_TITLE', name: 'Chức danh', tenantId: null, orgId: null, parentGroupCode: null, sortOrder: 1, isSystem: true, metadata: null, isDeleted: false },
  { id: 'g-job-position', code: 'JOB_POSITION', name: 'Chức vụ', tenantId: null, orgId: null, parentGroupCode: null, sortOrder: 2, isSystem: true, metadata: null, isDeleted: false },
  { id: 'g-job-grade', code: 'JOB_GRADE', name: 'Ngạch', tenantId: null, orgId: null, parentGroupCode: null, sortOrder: 3, isSystem: true, metadata: null, isDeleted: false },
  { id: 'g-job-step', code: 'JOB_STEP', name: 'Bậc', tenantId: null, orgId: null, parentGroupCode: 'JOB_GRADE', sortOrder: 4, isSystem: true, metadata: null, isDeleted: false },
  { id: 'g-unit-type', code: 'UNIT_TYPE', name: 'Loại đơn vị', tenantId: null, orgId: null, parentGroupCode: null, sortOrder: 5, isSystem: true, metadata: null, isDeleted: false },
]

const SEED_ITEMS: CatalogItem[] = [
  // ── JOB_TITLE ──
  { id: 'jt-01', groupCode: 'JOB_TITLE', code: 'KS', name: 'Kỹ sư', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'jt-02', groupCode: 'JOB_TITLE', code: 'KTV', name: 'Kế toán viên', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 2, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'jt-03', groupCode: 'JOB_TITLE', code: 'CN', name: 'Cử nhân', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 3, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },

  // ── JOB_POSITION (intra-group hierarchy: TGĐ → GĐ → PGĐ → TP → PP, NV) ──
  { id: 'jp-tgd', groupCode: 'JOB_POSITION', code: 'TGD', name: 'Tổng Giám đốc', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: { level: 1 }, isDeleted: false },
  { id: 'jp-gd', groupCode: 'JOB_POSITION', code: 'GD', name: 'Giám đốc', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: 'jp-tgd', sortOrder: 2, isActive: true, isHidden: false, isSystem: true, metadata: { level: 2 }, isDeleted: false },
  { id: 'jp-pgd', groupCode: 'JOB_POSITION', code: 'PGD', name: 'Phó Giám đốc', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: 'jp-gd', sortOrder: 3, isActive: true, isHidden: false, isSystem: true, metadata: { level: 3 }, isDeleted: false },
  { id: 'jp-tp', groupCode: 'JOB_POSITION', code: 'TP', name: 'Trưởng phòng', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: 'jp-gd', sortOrder: 4, isActive: true, isHidden: false, isSystem: true, metadata: { level: 4 }, isDeleted: false },
  { id: 'jp-pp', groupCode: 'JOB_POSITION', code: 'PP', name: 'Phó phòng', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: 'jp-tp', sortOrder: 5, isActive: true, isHidden: false, isSystem: true, metadata: { level: 5 }, isDeleted: false },
  { id: 'jp-nv', groupCode: 'JOB_POSITION', code: 'NV', name: 'Nhân viên', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: 'jp-tp', sortOrder: 6, isActive: true, isHidden: false, isSystem: true, metadata: { level: 6 }, isDeleted: false },

  // ── JOB_GRADE ──
  { id: 'jg-g1', groupCode: 'JOB_GRADE', code: 'G1', name: 'G1 Junior', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'jg-g2', groupCode: 'JOB_GRADE', code: 'G2', name: 'G2 Mid', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 2, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'jg-g3', groupCode: 'JOB_GRADE', code: 'G3', name: 'G3 Senior', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 3, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },

  // ── JOB_STEP (inter-group: each step → parent grade) ──
  { id: 'js-g1-1', groupCode: 'JOB_STEP', code: 'G1B1', name: 'Bậc 1', tenantId: null, orgId: null, parentItemId: 'jg-g1', parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'js-g1-2', groupCode: 'JOB_STEP', code: 'G1B2', name: 'Bậc 2', tenantId: null, orgId: null, parentItemId: 'jg-g1', parentInGroupItemId: null, sortOrder: 2, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'js-g2-1', groupCode: 'JOB_STEP', code: 'G2B1', name: 'Bậc 1', tenantId: null, orgId: null, parentItemId: 'jg-g2', parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'js-g3-1', groupCode: 'JOB_STEP', code: 'G3B1', name: 'Bậc 1', tenantId: null, orgId: null, parentItemId: 'jg-g3', parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },

  // ── UNIT_TYPE ──
  { id: 'ut-phong', groupCode: 'UNIT_TYPE', code: 'PHONG', name: 'Phòng', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 1, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'ut-ban', groupCode: 'UNIT_TYPE', code: 'BAN', name: 'Ban', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 2, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'ut-nhom', groupCode: 'UNIT_TYPE', code: 'NHOM', name: 'Nhóm', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 3, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },
  { id: 'ut-bp', groupCode: 'UNIT_TYPE', code: 'BP', name: 'Bộ phận', tenantId: null, orgId: null, parentItemId: null, parentInGroupItemId: null, sortOrder: 4, isActive: true, isHidden: false, isSystem: true, metadata: null, isDeleted: false },

  // ── Org override examples (GĐ → "Giám đốc ĐH", PGĐ hidden) ──
  { id: 'jp-gd-org', groupCode: 'JOB_POSITION', code: 'GD', name: 'Giám đốc ĐH', tenantId: TENANT_ID, orgId: ORG_ID, parentItemId: null, parentInGroupItemId: null, sortOrder: 2, isActive: true, isHidden: false, isSystem: false, metadata: { level: 2 }, isDeleted: false },
  { id: 'jp-pgd-org', groupCode: 'JOB_POSITION', code: 'PGD', name: 'Phó Giám đốc', tenantId: TENANT_ID, orgId: ORG_ID, parentItemId: null, parentInGroupItemId: 'jp-gd', sortOrder: 3, isActive: true, isHidden: true, isSystem: false, metadata: { level: 3 }, isDeleted: false },
]

// ─── Extension seed data ───────────────────────────────────

const SEED_EXTENSIONS: CatalogItemExtension[] = [
  { catalogItemId: 'ut-phong', icon: 'building', color: '#3b82f6' },
  { catalogItemId: 'ut-ban', icon: 'briefcase', color: '#6366f1' },
  { catalogItemId: 'ut-nhom', icon: 'users', color: '#22c55e' },
  { catalogItemId: 'ut-bp', icon: 'layers-3', color: '#f97316' },
  { catalogItemId: 'jp-tgd', icon: 'landmark', color: '#ef4444' },
  { catalogItemId: 'jp-gd', icon: 'building-2', color: '#8b5cf6' },
  { catalogItemId: 'jp-tp', icon: 'briefcase', color: '#3b82f6' },
]

// ─── localStorage persistence ───────────────────────────────

const LS_KEY_GROUPS = 'cat-proto-groups'
const LS_KEY_ITEMS = 'cat-proto-items'

function loadFromStorage<T>(key: string, fallback: T[]): T[] {
  try {
    const raw = localStorage.getItem(key)
    if (raw) return JSON.parse(raw) as T[]
  } catch { /* empty */ }
  return structuredClone(fallback)
}

function saveToStorage<T>(key: string, data: T[]): void {
  try {
    localStorage.setItem(key, JSON.stringify(data))
  } catch { /* empty */ }
}

// ─── Store ──────────────────────────────────────────────────

const LS_KEY_EXTENSIONS = 'cat-proto-extensions'

let groups: CatalogGroup[] = loadFromStorage(LS_KEY_GROUPS, SEED_GROUPS)
let items: CatalogItem[] = loadFromStorage(LS_KEY_ITEMS, SEED_ITEMS)
let extensions: CatalogItemExtension[] = loadFromStorage(LS_KEY_EXTENSIONS, SEED_EXTENSIONS)

function persistGroups() { saveToStorage(LS_KEY_GROUPS, groups) }
function persistItems() { saveToStorage(LS_KEY_ITEMS, items) }
function persistExtensions() { saveToStorage(LS_KEY_EXTENSIONS, extensions) }

export function resetStore(): void {
  groups = structuredClone(SEED_GROUPS)
  items = structuredClone(SEED_ITEMS)
  extensions = structuredClone(SEED_EXTENSIONS)
  persistGroups()
  persistItems()
  persistExtensions()
}

// ─── Scope helpers ──────────────────────────────────────────

export function scopeOf(tenantId: string | null, orgId: string | null): Scope {
  if (orgId) return 'org'
  if (tenantId) return 'tenant'
  return 'system'
}

function matchesScope(tenantId: string | null, orgId: string | null, scope: Scope): boolean {
  if (scope === 'system') return tenantId === null && orgId === null
  if (scope === 'tenant') return tenantId === TENANT_ID && orgId === null
  return tenantId === TENANT_ID && orgId === ORG_ID
}

function scopeTenantId(scope: Scope): string | null {
  return scope === 'system' ? null : TENANT_ID
}

function scopeOrgId(scope: Scope): string | null {
  return scope === 'org' ? ORG_ID : null
}

function scopePriority(scope: Scope): number {
  return scope === 'org' ? 3 : scope === 'tenant' ? 2 : 1
}

function visibleScopes(viewScope: Scope): Scope[] {
  if (viewScope === 'org') return ['system', 'tenant', 'org']
  if (viewScope === 'tenant') return ['system', 'tenant']
  return ['system']
}

// ─── Effective groups ───────────────────────────────────────

export function computeEffectiveGroups(viewScope: Scope): EffectiveGroup[] {
  const scopes = visibleScopes(viewScope)
  const alive = groups.filter(g => !g.isDeleted)

  const byCode = new Map<string, { group: CatalogGroup; scope: Scope; priority: number }[]>()
  for (const g of alive) {
    const s = scopeOf(g.tenantId, g.orgId)
    if (!scopes.includes(s)) continue
    const arr = byCode.get(g.code) ?? []
    arr.push({ group: g, scope: s, priority: scopePriority(s) })
    byCode.set(g.code, arr)
  }

  const result: EffectiveGroup[] = []
  for (const [, entries] of byCode) {
    entries.sort((a, b) => b.priority - a.priority)
    const winner = entries[0]
    const hasHigher = entries.length > 1 && entries.some(e => e.priority < winner.priority)
    result.push({
      id: hasHigher ? entries.find(e => e.priority < winner.priority)!.group.id : winner.group.id,
      code: winner.group.code,
      name: winner.group.name,
      parentGroupCode: winner.group.parentGroupCode,
      sortOrder: winner.group.sortOrder,
      isSystem: entries.some(e => e.group.isSystem),
      metadata: winner.group.metadata,
      scope: winner.scope,
      isOverridden: hasHigher,
    })
  }

  result.sort((a, b) => a.sortOrder - b.sortOrder)
  return result
}

// ─── Effective items ────────────────────────────────────────

export function computeEffectiveItems(groupCode: string, viewScope: Scope): EffectiveItem[] {
  const scopes = visibleScopes(viewScope)
  const alive = items.filter(i => !i.isDeleted && i.groupCode === groupCode)

  const byCode = new Map<string, { item: CatalogItem; scope: Scope; priority: number }[]>()
  for (const item of alive) {
    const s = scopeOf(item.tenantId, item.orgId)
    if (!scopes.includes(s)) continue
    const arr = byCode.get(item.code) ?? []
    arr.push({ item, scope: s, priority: scopePriority(s) })
    byCode.set(item.code, arr)
  }

  const result: EffectiveItem[] = []
  for (const [, entries] of byCode) {
    entries.sort((a, b) => b.priority - a.priority)
    const winner = entries[0]
    const base = entries.find(e => e.priority < winner.priority)
    const isOverridden = !!base

    // effectiveId = Id bản gốc (tầng cao nhất)
    const effectiveId = isOverridden ? entries[entries.length - 1].item.id : winner.item.id

    // parent resolution: winner có → dùng; không có → lấy từ gốc
    const parentItemId = winner.item.parentItemId ?? base?.item.parentItemId ?? null
    const parentInGroupItemId = winner.item.parentInGroupItemId ?? base?.item.parentInGroupItemId ?? null

    // filter hidden
    if (winner.item.isHidden) continue

    result.push({
      id: effectiveId,
      groupCode: winner.item.groupCode,
      code: winner.item.code,
      name: winner.item.name,
      parentItemId,
      parentInGroupItemId,
      sortOrder: winner.item.sortOrder,
      isActive: winner.item.isActive,
      isSystem: entries.some(e => e.item.isSystem),
      metadata: winner.item.metadata,
      scope: winner.scope,
      isOverridden,
    })
  }

  result.sort((a, b) => a.sortOrder - b.sortOrder)
  return result
}

// ─── Tree node helper ───────────────────────────────────────

export interface CatalogTreeNode {
  key: string
  data: EffectiveItem
  children: CatalogTreeNode[]
}

export function buildItemTree(effectiveItems: EffectiveItem[]): CatalogTreeNode[] {
  const nodeMap = new Map<string, CatalogTreeNode>()
  for (const item of effectiveItems) {
    nodeMap.set(item.id, { key: item.id, data: item, children: [] })
  }

  const roots: CatalogTreeNode[] = []
  for (const item of effectiveItems) {
    const node = nodeMap.get(item.id)!
    const parentId = item.parentInGroupItemId
    if (parentId && nodeMap.has(parentId)) {
      nodeMap.get(parentId)!.children.push(node)
    } else {
      roots.push(node)
    }
  }

  return roots
}

// ─── CRUD: Groups ───────────────────────────────────────────

export function getAllGroups(): CatalogGroup[] {
  return groups.filter(g => !g.isDeleted)
}

export function getGroupsByScope(scope: Scope): CatalogGroup[] {
  return groups.filter(g => !g.isDeleted && matchesScope(g.tenantId, g.orgId, scope))
}

export function createGroup(data: { code: string; name: string; parentGroupCode: string | null; sortOrder: number; metadata: Record<string, unknown> | null }, scope: Scope): CatalogGroup | string {
  const tid = scopeTenantId(scope)
  const oid = scopeOrgId(scope)
  // unique check
  const dup = groups.find(g => !g.isDeleted && g.code === data.code && g.tenantId === tid && g.orgId === oid)
  if (dup) return `Mã nhóm "${data.code}" đã tồn tại trong scope ${scope}`
  // parent group 1 level check
  if (data.parentGroupCode) {
    const parent = groups.find(g => !g.isDeleted && g.code === data.parentGroupCode)
    if (!parent) return `Nhóm cha "${data.parentGroupCode}" không tồn tại`
    if (parent.parentGroupCode) return `Nhóm cha "${data.parentGroupCode}" đã có nhóm cha — chỉ cho phép 1 cấp`
  }
  const g: CatalogGroup = {
    id: nextId(),
    code: data.code,
    name: data.name,
    tenantId: tid,
    orgId: oid,
    parentGroupCode: data.parentGroupCode,
    sortOrder: data.sortOrder,
    isSystem: false,
    metadata: data.metadata,
    isDeleted: false,
  }
  groups.push(g)
  persistGroups()
  return g
}

export function updateGroup(id: string, data: { name: string; sortOrder: number; metadata: Record<string, unknown> | null }): CatalogGroup | string {
  const g = groups.find(x => x.id === id)
  if (!g) return 'Nhóm không tồn tại'
  g.name = data.name
  g.sortOrder = data.sortOrder
  g.metadata = data.metadata
  persistGroups()
  return g
}

export function deleteGroup(id: string): true | string {
  const g = groups.find(x => x.id === id)
  if (!g) return 'Nhóm không tồn tại'
  if (g.isSystem) return 'Không thể xoá nhóm hệ thống'
  const hasItems = items.some(i => !i.isDeleted && i.groupCode === g.code && i.tenantId === g.tenantId && i.orgId === g.orgId)
  if (hasItems) return 'Không thể xoá nhóm còn mục'
  g.isDeleted = true
  persistGroups()
  return true
}

// ─── CRUD: Items ────────────────────────────────────────────

export function getItemsByGroupAndScope(groupCode: string, scope: Scope): CatalogItem[] {
  return items.filter(i => !i.isDeleted && i.groupCode === groupCode && matchesScope(i.tenantId, i.orgId, scope))
}

export function createItem(
  data: { groupCode: string; code: string; name: string; parentItemId: string | null; parentInGroupItemId: string | null; sortOrder: number; metadata: Record<string, unknown> | null },
  scope: Scope,
): CatalogItem | string {
  const tid = scopeTenantId(scope)
  const oid = scopeOrgId(scope)
  const dup = items.find(i => !i.isDeleted && i.groupCode === data.groupCode && i.code === data.code && i.tenantId === tid && i.orgId === oid)
  if (dup) return `Mã mục "${data.code}" đã tồn tại trong nhóm ${data.groupCode} scope ${scope}`
  const item: CatalogItem = {
    id: nextId(),
    groupCode: data.groupCode,
    code: data.code,
    name: data.name,
    tenantId: tid,
    orgId: oid,
    parentItemId: data.parentItemId,
    parentInGroupItemId: data.parentInGroupItemId,
    sortOrder: data.sortOrder,
    isActive: true,
    isHidden: false,
    isSystem: false,
    metadata: data.metadata,
    isDeleted: false,
  }
  items.push(item)
  persistItems()
  return item
}

export function updateItem(id: string, data: { name: string; parentInGroupItemId: string | null; sortOrder: number; isActive: boolean; metadata: Record<string, unknown> | null }): CatalogItem | string {
  const item = items.find(x => x.id === id)
  if (!item) return 'Mục không tồn tại'
  item.name = data.name
  item.parentInGroupItemId = data.parentInGroupItemId
  item.sortOrder = data.sortOrder
  item.isActive = data.isActive
  item.metadata = data.metadata
  persistItems()
  return item
}

export function overrideItem(
  originalCode: string,
  groupCode: string,
  scope: Scope,
  data: { name: string; parentInGroupItemId: string | null; sortOrder: number; isActive: boolean; isHidden: boolean; metadata: Record<string, unknown> | null },
): CatalogItem | string {
  const tid = scopeTenantId(scope)
  const oid = scopeOrgId(scope)

  // Check if override already exists
  const existing = items.find(i => !i.isDeleted && i.groupCode === groupCode && i.code === originalCode && i.tenantId === tid && i.orgId === oid)
  if (existing) {
    // Update existing override
    existing.name = data.name
    existing.parentInGroupItemId = data.parentInGroupItemId
    existing.sortOrder = data.sortOrder
    existing.isActive = data.isActive
    existing.isHidden = data.isHidden
    existing.metadata = data.metadata
    persistItems()
    return existing
  }

  // Check hide constraint: cannot hide item with children
  if (data.isHidden) {
    const effective = computeEffectiveItems(groupCode, scope)
    const original = effective.find(e => e.code === originalCode)
    if (original) {
      const hasChildren = effective.some(e => e.parentInGroupItemId === original.id)
      if (hasChildren) return 'Không thể ẩn mục có con — phải ẩn mục con trước'
    }
  }

  const item: CatalogItem = {
    id: nextId(),
    groupCode,
    code: originalCode,
    name: data.name,
    tenantId: tid,
    orgId: oid,
    parentItemId: null,
    parentInGroupItemId: data.parentInGroupItemId,
    sortOrder: data.sortOrder,
    isActive: data.isActive,
    isHidden: data.isHidden,
    isSystem: false,
    metadata: data.metadata,
    isDeleted: false,
  }
  items.push(item)
  persistItems()
  return item
}

export function hideItem(
  originalCode: string,
  groupCode: string,
  scope: Scope,
): true | string {
  // Check children constraint
  const effective = computeEffectiveItems(groupCode, scope)
  const original = effective.find(e => e.code === originalCode)
  if (original) {
    const hasChildren = effective.some(e => e.parentInGroupItemId === original.id)
    if (hasChildren) return 'Không thể ẩn mục có con — phải ẩn mục con trước'
  }

  const tid = scopeTenantId(scope)
  const oid = scopeOrgId(scope)
  const existing = items.find(i => !i.isDeleted && i.groupCode === groupCode && i.code === originalCode && i.tenantId === tid && i.orgId === oid)
  if (existing) {
    existing.isHidden = true
    persistItems()
    return true
  }

  // Create override with isHidden
  const baseItem = items.find(i => !i.isDeleted && i.groupCode === groupCode && i.code === originalCode)
  if (!baseItem) return 'Mục không tồn tại'

  items.push({
    id: nextId(),
    groupCode,
    code: originalCode,
    name: baseItem.name,
    tenantId: tid,
    orgId: oid,
    parentItemId: baseItem.parentItemId,
    parentInGroupItemId: baseItem.parentInGroupItemId,
    sortOrder: baseItem.sortOrder,
    isActive: baseItem.isActive,
    isHidden: true,
    isSystem: false,
    metadata: baseItem.metadata,
    isDeleted: false,
  })
  persistItems()
  return true
}

export function revertOverride(
  code: string,
  groupCode: string,
  scope: Scope,
): true | string {
  const tid = scopeTenantId(scope)
  const oid = scopeOrgId(scope)
  const override = items.find(i => !i.isDeleted && i.groupCode === groupCode && i.code === code && i.tenantId === tid && i.orgId === oid)
  if (!override) return 'Không có override để quay lại'
  if (override.isSystem) return 'Không thể quay lại mục hệ thống'
  override.isDeleted = true
  persistItems()
  return true
}

export function deleteItem(id: string): true | string {
  const item = items.find(x => x.id === id)
  if (!item) return 'Mục không tồn tại'
  if (item.isSystem) return 'Không thể xoá mục hệ thống'
  item.isDeleted = true
  persistItems()
  return true
}

// ─── Utility ────────────────────────────────────────────────

export function scopeLabel(scope: Scope): string {
  return scope === 'system' ? 'System' : scope === 'tenant' ? 'Tenant' : 'Org'
}

// ─── CRUD: Extensions (satellite — D5, CAT-BR-031) ────────

export function getExtension(catalogItemId: string): CatalogItemExtension | undefined {
  return extensions.find(e => e.catalogItemId === catalogItemId)
}

export function getExtensionsForGroup(groupCode: string, viewScope: Scope): Map<string, CatalogItemExtension> {
  const effective = computeEffectiveItems(groupCode, viewScope)
  const map = new Map<string, CatalogItemExtension>()
  for (const item of effective) {
    const ext = extensions.find(e => e.catalogItemId === item.id)
    if (ext) map.set(item.id, ext)
  }
  return map
}

export function setExtension(catalogItemId: string, data: { icon: string; color: string }): CatalogItemExtension {
  const existing = extensions.find(e => e.catalogItemId === catalogItemId)
  if (existing) {
    existing.icon = data.icon || 'circle'
    existing.color = data.color || '#64748b'
    persistExtensions()
    return existing
  }
  const ext: CatalogItemExtension = {
    catalogItemId,
    icon: data.icon || 'circle',
    color: data.color || '#64748b',
  }
  extensions.push(ext)
  persistExtensions()
  return ext
}

export function removeExtension(catalogItemId: string): void {
  extensions = extensions.filter(e => e.catalogItemId !== catalogItemId)
  persistExtensions()
}
