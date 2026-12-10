// ─── Types ─────────────────────────────────────────────────

export type ResetCycle = 'none' | 'yearly' | 'quarterly' | 'monthly'

export type NumberingTemplate = {
  id: string
  tenantId: string
  orgId: string
  key: string
  format: string
  resetCycle: ResetCycle
  step: number
  historyEnabled: boolean
  description: string
  isActive: boolean
  createdAt: string
}

export type NumberingSequence = {
  id: string
  templateId: string
  periodKey: string
  partitionKey: string
  counter: number
  state: Record<string, string>
  lastGeneratedAt: string
}

export type NumberingHistory = {
  id: number
  templateId: string
  periodKey: string
  partitionKey: string
  counter: number
  formattedValue: string
  generatedAt: string
  contextJson: Record<string, string>
  isDeleted: boolean
  deletedAt: string | null
}

export type GuardRule = {
  stateField: string
  op: 'lt' | 'lte' | 'eq' | 'neq'
  contextField: string
  label: string
}

export type WriteStateRule = {
  stateField: string
  contextField: string
}

export type NumberingPolicy = {
  templateKey: string
  guards: GuardRule[]
  writeStates: WriteStateRule[]
}

type Store = {
  templates: NumberingTemplate[]
  sequences: NumberingSequence[]
  history: NumberingHistory[]
  historySeq: number
  policies: NumberingPolicy[]
}

// ─── Helpers ───────────────────────────────────────────────

function uid(): string {
  return crypto.randomUUID()
}

function now(): string {
  return new Date().toISOString()
}

// ─── Seed ──────────────────────────────────────────────────

const TENANT = '00000000-0000-0000-0000-000000000001'
const ORG = '00000000-0000-0000-0000-000000000010'

const invId = uid()
const conId = uid()
const empId = uid()

function buildSeed(): Store {
  return {
    templates: [
      { id: invId, tenantId: TENANT, orgId: ORG, key: 'INVOICE', format: 'HD-{YYYY}-{SEQ:5}', resetCycle: 'yearly', step: 1, historyEnabled: true, description: 'Mã hoá đơn bán hàng', isActive: true, createdAt: '2026-01-15T08:00:00Z' },
      { id: conId, tenantId: TENANT, orgId: ORG, key: 'CONTRACT', format: 'HĐ-{YYYY}-{SEQ:4}', resetCycle: 'none', step: 1, historyEnabled: false, description: 'Số hợp đồng', isActive: true, createdAt: '2026-02-01T08:00:00Z' },
      { id: empId, tenantId: TENANT, orgId: ORG, key: 'EMPLOYEE', format: 'NV-{SEQ:4}', resetCycle: 'none', step: 1, historyEnabled: false, description: 'Mã nhân viên', isActive: true, createdAt: '2026-03-01T08:00:00Z' },
    ],
    sequences: [
      { id: uid(), templateId: invId, periodKey: '2026', partitionKey: '', counter: 42, state: { lastInvoiceDate: '2026-12-04' }, lastGeneratedAt: '2026-12-04T10:30:00Z' },
      { id: uid(), templateId: invId, periodKey: '2026', partitionKey: 'HN', counter: 18, state: { lastInvoiceDate: '2026-12-04' }, lastGeneratedAt: '2026-12-04T09:15:00Z' },
      { id: uid(), templateId: invId, periodKey: '2026', partitionKey: 'SG', counter: 12, state: { lastInvoiceDate: '2026-12-03' }, lastGeneratedAt: '2026-12-03T16:45:00Z' },
    ],
    history: [
      { id: 1, templateId: invId, periodKey: '2026', partitionKey: '', counter: 40, formattedValue: 'HD-2026-00040', generatedAt: '2026-12-02T08:00:00Z', contextJson: { invoiceId: 'inv-aaa', createdBy: 'user-01' }, isDeleted: false, deletedAt: null },
      { id: 2, templateId: invId, periodKey: '2026', partitionKey: '', counter: 41, formattedValue: 'HD-2026-00041', generatedAt: '2026-12-03T09:00:00Z', contextJson: { invoiceId: 'inv-bbb', createdBy: 'user-02' }, isDeleted: false, deletedAt: null },
      { id: 3, templateId: invId, periodKey: '2026', partitionKey: '', counter: 42, formattedValue: 'HD-2026-00042', generatedAt: '2026-12-04T10:30:00Z', contextJson: { invoiceId: 'inv-ccc', createdBy: 'user-01', invoiceDate: '2026-12-04' }, isDeleted: false, deletedAt: null },
      { id: 4, templateId: invId, periodKey: '2026', partitionKey: 'HN', counter: 17, formattedValue: 'HD-2026-00017', generatedAt: '2026-12-04T09:00:00Z', contextJson: { invoiceId: 'inv-ddd', createdBy: 'user-03', UNIT: 'HN' }, isDeleted: true, deletedAt: '2026-12-04T12:00:00Z' },
      { id: 5, templateId: invId, periodKey: '2026', partitionKey: 'HN', counter: 18, formattedValue: 'HD-2026-00018', generatedAt: '2026-12-04T09:15:00Z', contextJson: { invoiceId: 'inv-eee', createdBy: 'user-03', UNIT: 'HN' }, isDeleted: false, deletedAt: null },
    ],
    historySeq: 6,
    policies: [
      {
        templateKey: 'INVOICE',
        guards: [
          { stateField: 'lastInvoiceDate', op: 'lt' as const, contextField: 'invoiceDate', label: 'Ngày hoá đơn phải sau ngày cuối' },
        ],
        writeStates: [
          { stateField: 'lastInvoiceDate', contextField: 'invoiceDate' },
        ],
      },
    ],
  }
}

// ─── Persistence ───────────────────────────────────────────

const STORAGE_KEY = 'num-prototype-store'

function load(): Store {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (raw) return JSON.parse(raw)
  } catch { /* ignore */ }
  const seed = buildSeed()
  save(seed)
  return seed
}

function save(store: Store) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(store))
  } catch { /* ignore */ }
}

function mutate(fn: (store: Store) => void): Store {
  const s = load()
  fn(s)
  save(s)
  return s
}

// ─── Period ────────────────────────────────────────────────

export function computePeriodKey(cycle: ResetCycle): string {
  const d = new Date()
  switch (cycle) {
    case 'yearly': return String(d.getFullYear())
    case 'quarterly': return `${d.getFullYear()}-Q${Math.ceil((d.getMonth() + 1) / 3)}`
    case 'monthly': return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}`
    default: return ''
  }
}

// ─── Format ────────────────────────────────────────────────

export function formatNumber(
  fmt: string,
  counter: number,
  _step: number,
  context: Record<string, string>,
  periodKey: string,
): string {
  const d = new Date()
  const builtIn: Record<string, string> = {
    YYYY: String(d.getFullYear()),
    YY: String(d.getFullYear()).slice(-2),
    MM: String(d.getMonth() + 1).padStart(2, '0'),
    DD: String(d.getDate()).padStart(2, '0'),
    QQ: String(Math.ceil((d.getMonth() + 1) / 3)).padStart(2, '0'),
  }
  // period-aware overrides
  if (periodKey) {
    const parts = periodKey.split('-')
    if (parts[0]) builtIn['YYYY'] = parts[0]
  }

  let result = fmt
  // {SEQ:N}
  result = result.replace(/\{SEQ(?::(\d+))?\}/g, (_m, pad) => {
    const n = pad ? Number(pad) : 1
    return String(counter).padStart(n, '0')
  })
  // built-in
  for (const [k, v] of Object.entries(builtIn)) {
    result = result.replaceAll(`{${k}}`, v)
  }
  // context
  for (const [k, v] of Object.entries(context)) {
    result = result.replaceAll(`{${k}}`, v)
  }
  return result
}

// ─── Reset cycle label ─────────────────────────────────────

export const RESET_CYCLE_OPTIONS: { label: string; value: ResetCycle }[] = [
  { label: 'Không reset', value: 'none' },
  { label: 'Theo năm', value: 'yearly' },
  { label: 'Theo quý', value: 'quarterly' },
  { label: 'Theo tháng', value: 'monthly' },
]

export function resetCycleLabel(c: ResetCycle): string {
  return RESET_CYCLE_OPTIONS.find(o => o.value === c)?.label ?? c
}

// ─── Template CRUD ─────────────────────────────────────────

export function getTemplates(): NumberingTemplate[] {
  return load().templates
}

export function getTemplate(id: string): NumberingTemplate | undefined {
  return load().templates.find(t => t.id === id)
}

export type CreateTemplateInput = {
  key: string
  format: string
  resetCycle: ResetCycle
  step: number
  historyEnabled: boolean
  description: string
}

export function createTemplate(input: CreateTemplateInput): NumberingTemplate | string {
  const s = load()
  if (s.templates.some(t => t.key === input.key && t.isActive)) {
    return `Khoá "${input.key}" đã tồn tại`
  }
  if (!input.format.includes('{SEQ')) {
    return 'Format phải chứa placeholder {SEQ}'
  }
  const tpl: NumberingTemplate = {
    id: uid(),
    tenantId: TENANT,
    orgId: ORG,
    key: input.key.trim().toUpperCase(),
    format: input.format.trim(),
    resetCycle: input.resetCycle,
    step: input.step || 1,
    historyEnabled: input.historyEnabled,
    description: input.description.trim(),
    isActive: true,
    createdAt: now(),
  }
  s.templates.push(tpl)
  save(s)
  return tpl
}

export type UpdateTemplateInput = {
  format?: string
  resetCycle?: ResetCycle
  step?: number
  historyEnabled?: boolean
  description?: string
}

export function updateTemplate(id: string, input: UpdateTemplateInput): NumberingTemplate | string {
  let result: NumberingTemplate | string = 'Không tìm thấy mẫu số'
  mutate(s => {
    const tpl = s.templates.find(t => t.id === id)
    if (!tpl) return
    if (input.format !== undefined) {
      if (!input.format.includes('{SEQ')) { result = 'Format phải chứa placeholder {SEQ}'; return }
      tpl.format = input.format.trim()
    }
    if (input.resetCycle !== undefined) tpl.resetCycle = input.resetCycle
    if (input.step !== undefined) tpl.step = input.step || 1
    if (input.historyEnabled !== undefined) tpl.historyEnabled = input.historyEnabled
    if (input.description !== undefined) tpl.description = input.description.trim()
    result = { ...tpl }
  })
  return result
}

export function toggleTemplate(id: string): boolean {
  let ok = false
  mutate(s => {
    const tpl = s.templates.find(t => t.id === id)
    if (tpl) { tpl.isActive = !tpl.isActive; ok = true }
  })
  return ok
}

// ─── Sequence ──────────────────────────────────────────────

export function getSequences(templateId: string): NumberingSequence[] {
  return load().sequences.filter(s => s.templateId === templateId)
}

export function setCounter(seqId: string, value: number, force: boolean): string | true {
  let result: string | true = 'Không tìm thấy chuỗi'
  mutate(s => {
    const seq = s.sequences.find(sq => sq.id === seqId)
    if (!seq) return
    if (value < seq.counter && !force) {
      result = `Giá trị ${value} nhỏ hơn counter hiện tại ${seq.counter}. Dùng force để xác nhận.`
      return
    }
    seq.counter = value
    result = true
  })
  return result
}

// ─── Generate ──────────────────────────────────────────────

export type GenerateResult = {
  counter: number
  formattedValue: string
  periodKey: string
  partition: string
  timestamp: string
}

export function generateNext(
  templateKey: string,
  partition?: string,
  context?: Record<string, string>,
): GenerateResult | string {
  const s = load()
  const tpl = s.templates.find(t => t.key === templateKey && t.isActive)
  if (!tpl) return `Mẫu số "${templateKey}" không tồn tại hoặc đã vô hiệu hoá`

  // Check placeholders
  const placeholderRe = /\{(\w+)(?::\d+)?\}/g
  const builtInKeys = new Set(['SEQ', 'YYYY', 'YY', 'MM', 'DD', 'QQ'])
  let m: RegExpExecArray | null
  while ((m = placeholderRe.exec(tpl.format)) !== null) {
    const pk = m[1]
    if (!builtInKeys.has(pk) && !(context && pk in context)) {
      return `Thiếu giá trị cho placeholder {${pk}}`
    }
  }

  const pKey = computePeriodKey(tpl.resetCycle)
  const pPart = (partition ?? '').trim()

  let seq = s.sequences.find(
    sq => sq.templateId === tpl.id && sq.periodKey === pKey && sq.partitionKey === pPart,
  )
  if (!seq) {
    seq = {
      id: uid(),
      templateId: tpl.id,
      periodKey: pKey,
      partitionKey: pPart,
      counter: 0,
      state: {},
      lastGeneratedAt: '',
    }
    s.sequences.push(seq)
  }

  // Guard check (NUM-FR-105)
  const policy = s.policies.find(p => p.templateKey === tpl.key)
  if (policy) {
    for (const guard of policy.guards) {
      const stateVal = seq.state[guard.stateField] ?? ''
      const ctxVal = context?.[guard.contextField] ?? ''
      if (!ctxVal) {
        return `Guard "${guard.label}": thiếu giá trị context "${guard.contextField}"`
      }
      let pass = false
      switch (guard.op) {
        case 'lt': pass = stateVal < ctxVal; break
        case 'lte': pass = stateVal <= ctxVal; break
        case 'eq': pass = stateVal === ctxVal; break
        case 'neq': pass = stateVal !== ctxVal; break
      }
      if (!stateVal) pass = true
      if (!pass) {
        return `Guard "${guard.label}": giá trị "${guard.contextField}" = "${ctxVal}" không thoả điều kiện (state "${guard.stateField}" = "${stateVal}")`
      }
    }
  }

  seq.counter += tpl.step
  seq.lastGeneratedAt = now()

  // Write state (NUM-FR-105)
  if (policy) {
    for (const ws of policy.writeStates) {
      const val = context?.[ws.contextField]
      if (val !== undefined) {
        seq.state[ws.stateField] = val
      }
    }
  }

  const formatted = formatNumber(tpl.format, seq.counter, tpl.step, context ?? {}, pKey)

  if (tpl.historyEnabled) {
    s.historySeq += 1
    s.history.push({
      id: s.historySeq,
      templateId: tpl.id,
      periodKey: pKey,
      partitionKey: pPart,
      counter: seq.counter,
      formattedValue: formatted,
      generatedAt: now(),
      contextJson: context ?? {},
      isDeleted: false,
      deletedAt: null,
    })
  }

  save(s)
  return { counter: seq.counter, formattedValue: formatted, periodKey: pKey, partition: pPart, timestamp: now() }
}

// ─── History ───────────────────────────────────────────────

export type HistoryFilter = {
  status?: 'all' | 'active' | 'deleted'
}

export function getHistory(templateId: string, filter?: HistoryFilter): NumberingHistory[] {
  const rows = load().history.filter(h => h.templateId === templateId)
  const status = filter?.status ?? 'active'
  if (status === 'active') return rows.filter(h => !h.isDeleted)
  if (status === 'deleted') return rows.filter(h => h.isDeleted)
  return rows
}

export function findByContext(templateId: string, field: string, value: string): NumberingHistory[] {
  return load().history.filter(
    h => h.templateId === templateId && !h.isDeleted && h.contextJson[field] === value,
  )
}

export function softDeleteHistory(id: number): boolean {
  let ok = false
  mutate(s => {
    const h = s.history.find(r => r.id === id)
    if (h && !h.isDeleted) { h.isDeleted = true; h.deletedAt = now(); ok = true }
  })
  return ok
}

// ─── Policy ───────────────────────────────────────────────

export function getPolicies(): NumberingPolicy[] {
  return load().policies
}

export function getPolicy(templateKey: string): NumberingPolicy | undefined {
  return load().policies.find(p => p.templateKey === templateKey)
}

export function savePolicy(policy: NumberingPolicy): void {
  mutate(s => {
    const idx = s.policies.findIndex(p => p.templateKey === policy.templateKey)
    if (idx >= 0) s.policies[idx] = policy
    else s.policies.push(policy)
  })
}

export function removePolicy(templateKey: string): void {
  mutate(s => {
    s.policies = s.policies.filter(p => p.templateKey !== templateKey)
  })
}

export function opLabel(op: GuardRule['op']): string {
  switch (op) {
    case 'lt': return '<'
    case 'lte': return '≤'
    case 'eq': return '='
    case 'neq': return '≠'
  }
}

// ─── Format preview ───────────────────────────────────────

export function formatPreview(fmt: string, context?: Record<string, string>): string {
  try {
    return formatNumber(fmt, 1, 1, context ?? {}, computePeriodKey('yearly'))
  } catch {
    return '(lỗi format)'
  }
}

// ─── Reset ─────────────────────────────────────────────────

export function resetStore() {
  save(buildSeed())
}
