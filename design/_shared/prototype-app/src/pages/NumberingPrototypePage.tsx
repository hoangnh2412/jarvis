/**
 * Prototype module NUM — Sinh số tuần tự
 *
 * UC: NUM-UC-001 (quản lý mẫu số), NUM-UC-002 (xem/điều chỉnh chuỗi),
 *     NUM-UC-101 (cấp số mới),
 *     NUM-UC-201 (tra cứu lịch sử), NUM-UC-202 (xoá mềm lịch sử)
 *
 * FR: NUM-FR-001..007 (template CRUD + chuỗi + set counter),
 *     NUM-FR-101..105 (cấp số + format + partition + reset + hook),
 *     NUM-FR-201..204 (ghi lịch sử + danh sách + tra cứu + xoá mềm)
 */

import { useState, useCallback, useMemo } from 'react'
import {
  PageHeader,
  ConfirmDialog,
  FeatureDialog,
  Tag,
  notify,
} from '@platform/core'
import { Button } from 'primereact/button'
import {
  Hash,
  Pencil,
  Play,
  Plus,
  Power,
  RotateCcw,
  Search,
  Shield,
  SlidersHorizontal,
  Trash2,
  X,
} from 'lucide-react'
import {
  getTemplates,
  getTemplate,
  createTemplate,
  updateTemplate,
  toggleTemplate,
  getSequences,
  setCounter,
  generateNext,
  getHistory,
  findByContext,
  softDeleteHistory,
  resetStore,
  resetCycleLabel,
  getPolicy,
  savePolicy,
  removePolicy,
  formatPreview,
  opLabel,
  RESET_CYCLE_OPTIONS,
  type NumberingTemplate,
  type NumberingSequence,
  type NumberingHistory,
  type ResetCycle,
  type HistoryFilter,
  type GuardRule,
  type WriteStateRule,
} from './numbering/mock'

// ─── Styles (from CatalogPrototypePage) ────────────────────

const labelClass = 'block text-sm font-medium text-slate-700 mb-1'
const inputClass =
  'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500'
const selectClass =
  'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50'
const checkboxClass = 'h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500'

const tabBase =
  'inline-flex h-9 items-center gap-1.5 rounded-lg px-4 text-sm font-medium transition-colors'
const tabActive = `${tabBase} bg-teal-600 text-white shadow-sm`
const tabInactive = `${tabBase} border border-slate-300 bg-white text-slate-700 hover:bg-slate-50`

type Tab = 'template' | 'generate' | 'history'

// ─── Main ──────────────────────────────────────────────────

export function NumberingPrototypePage() {
  const [tab, setTab] = useState<Tab>('template')
  const [refreshKey, setRefreshKey] = useState(0)
  const refresh = useCallback(() => setRefreshKey(k => k + 1), [])

  const [resetConfirmOpen, setResetConfirmOpen] = useState(false)

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Sinh số tuần tự"
        description="Quản lý mẫu số, cấp số, lịch sử — module NUM"
        actions={
          <div className="flex items-center gap-2">
            <Button
              unstyled
              className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 text-sm font-medium text-slate-700 shadow-sm transition-colors hover:bg-slate-50"
              onClick={() => setResetConfirmOpen(true)}
            >
              <RotateCcw className="h-3.5 w-3.5" />
              Đặt lại dữ liệu
            </Button>
          </div>
        }
      />

      {/* Tabs */}
      <div className="flex gap-2">
        <button type="button" className={tab === 'template' ? tabActive : tabInactive} onClick={() => setTab('template')}>
          <SlidersHorizontal className="h-3.5 w-3.5" /> Mẫu số
        </button>
        <button type="button" className={tab === 'generate' ? tabActive : tabInactive} onClick={() => setTab('generate')}>
          <Play className="h-3.5 w-3.5" /> Cấp số
        </button>
        <button type="button" className={tab === 'history' ? tabActive : tabInactive} onClick={() => setTab('history')}>
          <Search className="h-3.5 w-3.5" /> Lịch sử
        </button>
      </div>

      {tab === 'template' && <TemplateTab refreshKey={refreshKey} refresh={refresh} />}
      {tab === 'generate' && <GenerateTab refreshKey={refreshKey} refresh={refresh} />}
      {tab === 'history' && <HistoryTab refreshKey={refreshKey} refresh={refresh} />}

      <ConfirmDialog
        open={resetConfirmOpen}
        onClose={() => setResetConfirmOpen(false)}
        onConfirm={() => { resetStore(); refresh(); setResetConfirmOpen(false); notify.info('Dữ liệu đã trở về trạng thái ban đầu') }}
        title="Đặt lại dữ liệu"
        description="Đặt lại toàn bộ dữ liệu prototype về trạng thái ban đầu?"
        variant="danger"
        confirmText="Đặt lại"
      />
    </div>
  )
}

// ═══════════════════════════════════════════════════════════
// Tab 1 — Mẫu số (num-template)
// ═══════════════════════════════════════════════════════════

function TemplateTab({ refreshKey, refresh }: { refreshKey: number; refresh: () => void }) {
  const templates = useMemo(() => getTemplates(), [refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const selected = useMemo(() => (selectedId ? getTemplate(selectedId) : undefined), [selectedId, refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps
  const sequences = useMemo(() => (selected ? getSequences(selected.id) : []), [selected, refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps
  const policy = useMemo(() => (selected ? getPolicy(selected.key) : undefined), [selected, refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps

  // Search
  const [searchQuery, setSearchQuery] = useState('')
  const filteredTemplates = useMemo(() => {
    if (!searchQuery.trim()) return templates
    const q = searchQuery.toLowerCase()
    return templates.filter(t => t.key.toLowerCase().includes(q) || t.description.toLowerCase().includes(q))
  }, [templates, searchQuery])

  // Template dialog
  const [tplDialogOpen, setTplDialogOpen] = useState(false)
  const [tplDialogMode, setTplDialogMode] = useState<'create' | 'edit'>('create')
  const [tplForm, setTplForm] = useState({ key: '', format: '', resetCycle: 'none' as ResetCycle, step: 1, historyEnabled: false, description: '' })

  // Set counter dialog
  const [counterDialogOpen, setCounterDialogOpen] = useState(false)
  const [counterSeq, setCounterSeq] = useState<NumberingSequence | null>(null)
  const [counterValue, setCounterValue] = useState(0)
  const [counterForce, setCounterForce] = useState(false)

  // Policy dialog
  const [policyDialogOpen, setPolicyDialogOpen] = useState(false)
  const [policyGuards, setPolicyGuards] = useState<GuardRule[]>([])
  const [policyWrites, setPolicyWrites] = useState<WriteStateRule[]>([])

  const openPolicyDialog = (tpl: NumberingTemplate) => {
    const existing = getPolicy(tpl.key)
    setPolicyGuards(existing?.guards ? existing.guards.map(g => ({ ...g })) : [])
    setPolicyWrites(existing?.writeStates ? existing.writeStates.map(w => ({ ...w })) : [])
    setPolicyDialogOpen(true)
  }

  const savePolicyDialog = () => {
    if (!selected) return
    if (policyGuards.length === 0 && policyWrites.length === 0) {
      removePolicy(selected.key)
    } else {
      savePolicy({ templateKey: selected.key, guards: policyGuards, writeStates: policyWrites })
    }
    setPolicyDialogOpen(false)
    refresh()
    notify.success('Đã lưu cấu hình hook')
  }

  // Confirm
  const [confirmDialog, setConfirmDialog] = useState<{ open: boolean; title: string; description: string; onConfirm: () => void }>({ open: false, title: '', description: '', onConfirm: () => {} })

  const openCreate = () => {
    setTplDialogMode('create')
    setTplForm({ key: '', format: '', resetCycle: 'none', step: 1, historyEnabled: false, description: '' })
    setTplDialogOpen(true)
  }

  const openEdit = (tpl: NumberingTemplate) => {
    setTplDialogMode('edit')
    setTplForm({ key: tpl.key, format: tpl.format, resetCycle: tpl.resetCycle, step: tpl.step, historyEnabled: tpl.historyEnabled, description: tpl.description })
    setTplDialogOpen(true)
  }

  const saveTpl = () => {
    if (tplDialogMode === 'create') {
      if (!tplForm.key.trim() || !tplForm.format.trim()) { notify.error('Khoá và format là bắt buộc'); return }
      const r = createTemplate({ key: tplForm.key, format: tplForm.format, resetCycle: tplForm.resetCycle, step: tplForm.step, historyEnabled: tplForm.historyEnabled, description: tplForm.description })
      if (typeof r === 'string') { notify.error(r); return }
      notify.success(`Đã tạo mẫu "${r.key}"`)
    } else if (selected) {
      const r = updateTemplate(selected.id, { format: tplForm.format, resetCycle: tplForm.resetCycle, step: tplForm.step, historyEnabled: tplForm.historyEnabled, description: tplForm.description })
      if (typeof r === 'string') { notify.error(r); return }
      notify.success(`Đã cập nhật mẫu "${(r as NumberingTemplate).key}"`)
    }
    setTplDialogOpen(false)
    refresh()
  }

  const askToggle = (tpl: NumberingTemplate) => {
    setConfirmDialog({
      open: true,
      title: tpl.isActive ? 'Vô hiệu hoá mẫu' : 'Kích hoạt mẫu',
      description: `${tpl.isActive ? 'Vô hiệu hoá' : 'Kích hoạt'} mẫu "${tpl.key}"?`,
      onConfirm: () => { toggleTemplate(tpl.id); refresh(); setConfirmDialog(d => ({ ...d, open: false })); notify.success(`Đã ${tpl.isActive ? 'vô hiệu hoá' : 'kích hoạt'} mẫu "${tpl.key}"`) },
    })
  }

  const openSetCounter = (seq: NumberingSequence) => {
    setCounterSeq(seq)
    setCounterValue(seq.counter)
    setCounterForce(false)
    setCounterDialogOpen(true)
  }

  const saveCounter = () => {
    if (!counterSeq) return
    const r = setCounter(counterSeq.id, counterValue, counterForce)
    if (r !== true) { notify.error(r); return }
    notify.success(`Counter đã cập nhật thành ${counterValue}`)
    setCounterDialogOpen(false)
    refresh()
  }

  return (
    <>
      <div className="flex gap-4" style={{ minHeight: 480 }}>
        {/* Left: template list */}
        <div className="w-[340px] shrink-0 overflow-hidden rounded-lg border border-slate-200 bg-white">
          <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
            <h3 className="text-sm font-semibold text-slate-700">Mẫu số</h3>
            <Button unstyled className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm hover:bg-teal-700" onClick={openCreate}>
              <Plus className="h-3.5 w-3.5" /> Tạo mới
            </Button>
          </div>
          <div className="px-3 py-2 border-b border-slate-100">
            <input
              type="text"
              value={searchQuery}
              onChange={e => setSearchQuery(e.target.value)}
              placeholder="Tìm theo khoá hoặc mô tả..."
              className="w-full h-8 rounded-lg border border-slate-200 bg-slate-50 px-3 text-xs outline-none placeholder:text-slate-400 focus:border-teal-500 focus:bg-white"
            />
          </div>
          <div className="max-h-[400px] overflow-y-auto">
            {filteredTemplates.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-slate-400">{searchQuery ? 'Không tìm thấy mẫu số' : 'Chưa có mẫu số'}</div>
            ) : filteredTemplates.map(tpl => (
              <div
                key={tpl.id}
                className={`flex cursor-pointer items-center justify-between border-b border-slate-100 px-4 py-2.5 transition-colors hover:bg-slate-50 ${selectedId === tpl.id ? 'bg-teal-50 border-l-2 border-l-teal-500' : ''}`}
                onClick={() => setSelectedId(tpl.id)}
              >
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2">
                    <Hash className="h-3.5 w-3.5 shrink-0 text-slate-400" />
                    <span className="truncate text-sm font-medium text-slate-800">{tpl.key}</span>
                  </div>
                  <div className="mt-0.5 flex items-center gap-1.5">
                    <span className="text-xs text-slate-400 truncate">{tpl.format}</span>
                    {!tpl.isActive && <Tag value="Vô hiệu" severity="danger" className="text-[10px]" />}
                    {tpl.historyEnabled && <Tag value="Lịch sử" severity="info" className="text-[10px]" />}
                  </div>
                </div>
                <div className="flex shrink-0 gap-0.5">
                  <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700" title="Sửa" onClick={e => { e.stopPropagation(); openEdit(tpl) }}><Pencil className="h-3.5 w-3.5" /></button>
                  <button type="button" className={`inline-flex h-7 w-7 items-center justify-center rounded ${tpl.isActive ? 'text-slate-400 hover:bg-red-50 hover:text-red-600' : 'text-green-500 hover:bg-green-50 hover:text-green-700'}`} title={tpl.isActive ? 'Vô hiệu hoá' : 'Kích hoạt'} onClick={e => { e.stopPropagation(); askToggle(tpl) }}><Power className="h-3.5 w-3.5" /></button>
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* Right: detail + sequences */}
        <div className="flex-1 overflow-hidden rounded-lg border border-slate-200 bg-white">
          {selected ? (
            <>
              <div className="border-b border-slate-200 px-4 py-3">
                <h3 className="text-sm font-semibold text-slate-700">Chi tiết — {selected.key}</h3>
              </div>
              <div className="px-4 py-3 space-y-3 text-sm">
                <div className="grid grid-cols-2 gap-x-6 gap-y-2">
                  <div><span className="text-slate-500">Format:</span> <code className="ml-1 rounded bg-slate-100 px-1.5 py-0.5 text-xs">{selected.format}</code></div>
                  <div><span className="text-slate-500">Reset:</span> <span className="ml-1">{resetCycleLabel(selected.resetCycle)}</span></div>
                  <div><span className="text-slate-500">Bước nhảy:</span> <span className="ml-1">{selected.step}</span></div>
                  <div><span className="text-slate-500">Lịch sử:</span> <span className="ml-1">{selected.historyEnabled ? 'Bật' : 'Tắt'}</span></div>
                  <div className="col-span-2"><span className="text-slate-500">Mô tả:</span> <span className="ml-1">{selected.description || '—'}</span></div>
                </div>

                <div className="pt-2">
                  <h4 className="text-xs font-semibold uppercase tracking-wide text-slate-500 mb-2">Chuỗi đang chạy</h4>
                  {sequences.length === 0 ? (
                    <div className="text-sm text-slate-400">Chưa có chuỗi nào</div>
                  ) : (
                    <table className="w-full text-sm">
                      <thead className="bg-slate-50 text-left">
                        <tr className="border-b border-slate-200">
                          <th className="px-3 py-2 font-medium text-slate-600">Chu kỳ</th>
                          <th className="px-3 py-2 font-medium text-slate-600">Đơn vị</th>
                          <th className="px-3 py-2 font-medium text-slate-600 text-right">Counter</th>
                          <th className="px-3 py-2 font-medium text-slate-600">Lần cấp cuối</th>
                          <th className="px-3 py-2 font-medium text-slate-600">State</th>
                          <th className="px-3 py-2 font-medium text-slate-600" style={{ width: 60 }}>Thao tác</th>
                        </tr>
                      </thead>
                      <tbody>
                        {sequences.map(seq => (
                          <tr key={seq.id} className="border-b border-slate-100 hover:bg-slate-50">
                            <td className="px-3 py-2">{seq.periodKey || '—'}</td>
                            <td className="px-3 py-2">{seq.partitionKey || '(chung)'}</td>
                            <td className="px-3 py-2 text-right font-mono font-semibold">{seq.counter}</td>
                            <td className="px-3 py-2 text-xs text-slate-500">{seq.lastGeneratedAt ? new Date(seq.lastGeneratedAt).toLocaleString('vi-VN') : '—'}</td>
                            <td className="px-3 py-2">
                              {Object.keys(seq.state).length > 0 ? (
                                <div className="flex flex-wrap gap-1">
                                  {Object.entries(seq.state).map(([k, v]) => (
                                    <span key={k} className="inline-flex items-center rounded bg-violet-50 px-1.5 py-0.5 text-[10px] text-violet-700">
                                      {k}={typeof v === 'string' && v.length > 10 ? v.slice(0, 10) + '…' : v}
                                    </span>
                                  ))}
                                </div>
                              ) : (
                                <span className="text-xs text-slate-300">—</span>
                              )}
                            </td>
                            <td className="px-3 py-2">
                              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700" title="Đặt lại counter" onClick={() => openSetCounter(seq)}>
                                <SlidersHorizontal className="h-3.5 w-3.5" />
                              </button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  )}
                </div>
                {/* Policy / Hook */}
                <div className="pt-2 border-t border-slate-100 mt-3">
                  <div className="flex items-center justify-between mb-2">
                    <h4 className="text-xs font-semibold uppercase tracking-wide text-slate-500 flex items-center gap-1.5">
                      <Shield className="h-3.5 w-3.5" /> Hook (Guard + State)
                    </h4>
                    <button
                      type="button"
                      className="inline-flex items-center gap-1 text-xs text-teal-600 hover:text-teal-800"
                      onClick={() => openPolicyDialog(selected)}
                    >
                      <Pencil className="h-3 w-3" /> Cấu hình
                    </button>
                  </div>
                  {policy ? (
                    <div className="space-y-2">
                      {policy.guards.length > 0 && (
                        <div>
                          <span className="text-xs font-medium text-slate-500">Guard:</span>
                          {policy.guards.map((g, i) => (
                            <div key={i} className="ml-2 text-xs text-slate-600">
                              <code className="rounded bg-amber-50 px-1 py-0.5 text-amber-700">state.{g.stateField} {opLabel(g.op)} context.{g.contextField}</code>
                              <span className="ml-1 text-slate-400">— {g.label}</span>
                            </div>
                          ))}
                        </div>
                      )}
                      {policy.writeStates.length > 0 && (
                        <div>
                          <span className="text-xs font-medium text-slate-500">Write state:</span>
                          {policy.writeStates.map((ws, i) => (
                            <div key={i} className="ml-2 text-xs text-slate-600">
                              <code className="rounded bg-blue-50 px-1 py-0.5 text-blue-700">state.{ws.stateField} ← context.{ws.contextField}</code>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  ) : (
                    <p className="text-xs text-slate-400">Chưa có hook — cấp số không kiểm tra điều kiện gì thêm</p>
                  )}
                </div>
              </div>
            </>
          ) : (
            <div className="flex h-full items-center justify-center text-sm text-slate-400" style={{ minHeight: 400 }}>
              Chọn một mẫu số ở bên trái để xem chi tiết
            </div>
          )}
        </div>
      </div>

      {/* Template dialog */}
      <FeatureDialog
        open={tplDialogOpen}
        onClose={() => setTplDialogOpen(false)}
        title={tplDialogMode === 'create' ? 'Tạo mẫu số' : `Sửa mẫu — ${selected?.key}`}
        description="Mỗi mẫu quy định format, chu kỳ reset, bước nhảy"
        onSubmit={e => { e.preventDefault(); saveTpl() }}
        submitLabel={tplDialogMode === 'create' ? 'Tạo' : 'Lưu'}
        size="md"
      >
        <div className="flex flex-col gap-4">
          <div>
            <label className={labelClass}>Khoá *</label>
            <input type="text" value={tplForm.key} onChange={e => setTplForm(f => ({ ...f, key: e.target.value }))} disabled={tplDialogMode === 'edit'} placeholder="VD: INVOICE" className={`${inputClass} uppercase`} />
          </div>
          <div>
            <label className={labelClass}>Format *</label>
            <input type="text" value={tplForm.format} onChange={e => setTplForm(f => ({ ...f, format: e.target.value }))} placeholder="VD: HD-{YYYY}-{SEQ:5}" className={inputClass} />
            <p className="mt-1 text-xs text-slate-400">Placeholder: {'{SEQ:N}'}, {'{YYYY}'}, {'{YY}'}, {'{MM}'}, {'{DD}'}, {'{QQ}'} + tuỳ biến</p>
          </div>
          <div>
            <label className={labelClass}>Chu kỳ reset</label>
            <select value={tplForm.resetCycle} onChange={e => setTplForm(f => ({ ...f, resetCycle: e.target.value as ResetCycle }))} className={selectClass}>
              {RESET_CYCLE_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
            </select>
          </div>
          <div>
            <label className={labelClass}>Bước nhảy</label>
            <input type="number" value={tplForm.step} onChange={e => setTplForm(f => ({ ...f, step: Number(e.target.value) || 1 }))} min={1} className={inputClass} />
          </div>
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={tplForm.historyEnabled} onChange={e => setTplForm(f => ({ ...f, historyEnabled: e.target.checked }))} className={checkboxClass} />
            Bật ghi lịch sử
          </label>
          <div>
            <label className={labelClass}>Mô tả</label>
            <input type="text" value={tplForm.description} onChange={e => setTplForm(f => ({ ...f, description: e.target.value }))} placeholder="Mô tả ngắn" className={inputClass} />
          </div>
        </div>
      </FeatureDialog>

      {/* Set counter dialog */}
      <FeatureDialog
        open={counterDialogOpen}
        onClose={() => setCounterDialogOpen(false)}
        title={`Đặt lại counter — ${counterSeq?.partitionKey || '(chung)'} / ${counterSeq?.periodKey || '—'}`}
        description={`Counter hiện tại: ${counterSeq?.counter ?? 0}`}
        onSubmit={e => { e.preventDefault(); saveCounter() }}
        submitLabel="Lưu"
        size="sm"
      >
        <div className="flex flex-col gap-4">
          <div>
            <label className={labelClass}>Giá trị mới</label>
            <input type="number" value={counterValue} onChange={e => setCounterValue(Number(e.target.value) || 0)} min={0} className={inputClass} />
          </div>
          {counterSeq && counterValue < counterSeq.counter && (
            <div className="rounded-lg bg-amber-50 p-3 text-xs text-amber-700">
              ⚠ Giá trị {counterValue} nhỏ hơn counter hiện tại {counterSeq.counter}. Có thể gây trùng số.
            </div>
          )}
          <label className="flex items-center gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={counterForce} onChange={e => setCounterForce(e.target.checked)} className={checkboxClass} />
            Xác nhận cho phép giá trị nhỏ hơn (force)
          </label>
        </div>
      </FeatureDialog>

      {/* Policy dialog */}
      <FeatureDialog
        open={policyDialogOpen}
        onClose={() => setPolicyDialogOpen(false)}
        title={`Cấu hình Hook — ${selected?.key}`}
        description="Guard kiểm tra điều kiện, Write State lưu giá trị sau khi cấp số"
        onSubmit={e => { e.preventDefault(); savePolicyDialog() }}
        submitLabel="Lưu"
        size="lg"
      >
        <div className="flex flex-col gap-6">
          {/* Guards */}
          <div>
            <div className="flex items-center justify-between mb-2">
              <label className="text-sm font-semibold text-slate-700">Guard (điều kiện)</label>
              <button type="button" className="inline-flex items-center gap-1 text-xs text-teal-600 hover:text-teal-800" onClick={() => setPolicyGuards(g => [...g, { stateField: '', op: 'lt' as const, contextField: '', label: '' }])}>
                <Plus className="h-3 w-3" /> Thêm
              </button>
            </div>
            {policyGuards.length === 0 ? (
              <p className="text-xs text-slate-400">Không có guard — cấp số luôn thành công</p>
            ) : (
              <div className="space-y-2">
                {policyGuards.map((g, i) => (
                  <div key={i} className="flex items-center gap-2 rounded-lg border border-slate-200 p-2">
                    <input type="text" value={g.stateField} onChange={e => setPolicyGuards(gs => gs.map((gg, ii) => ii === i ? { ...gg, stateField: e.target.value } : gg))} placeholder="state field" className={`${inputClass} !w-28 !h-8 !text-xs`} />
                    <select value={g.op} onChange={e => setPolicyGuards(gs => gs.map((gg, ii) => ii === i ? { ...gg, op: e.target.value as GuardRule['op'] } : gg))} className="h-8 w-14 rounded-lg border border-slate-300 bg-white px-2 text-xs outline-none focus:border-teal-600">
                      <option value="lt">&lt;</option>
                      <option value="lte">≤</option>
                      <option value="eq">=</option>
                      <option value="neq">≠</option>
                    </select>
                    <input type="text" value={g.contextField} onChange={e => setPolicyGuards(gs => gs.map((gg, ii) => ii === i ? { ...gg, contextField: e.target.value } : gg))} placeholder="context field" className={`${inputClass} !w-28 !h-8 !text-xs`} />
                    <input type="text" value={g.label} onChange={e => setPolicyGuards(gs => gs.map((gg, ii) => ii === i ? { ...gg, label: e.target.value } : gg))} placeholder="Mô tả" className={`${inputClass} flex-1 !h-8 !text-xs`} />
                    <button type="button" className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600" onClick={() => setPolicyGuards(gs => gs.filter((_, ii) => ii !== i))}>
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                ))}
              </div>
            )}
          </div>

          {/* Write States */}
          <div>
            <div className="flex items-center justify-between mb-2">
              <label className="text-sm font-semibold text-slate-700">Write State (lưu sau cấp số)</label>
              <button type="button" className="inline-flex items-center gap-1 text-xs text-teal-600 hover:text-teal-800" onClick={() => setPolicyWrites(w => [...w, { stateField: '', contextField: '' }])}>
                <Plus className="h-3 w-3" /> Thêm
              </button>
            </div>
            {policyWrites.length === 0 ? (
              <p className="text-xs text-slate-400">Không lưu state sau khi cấp số</p>
            ) : (
              <div className="space-y-2">
                {policyWrites.map((ws, i) => (
                  <div key={i} className="flex items-center gap-2 rounded-lg border border-slate-200 p-2">
                    <span className="text-xs text-slate-500 shrink-0">state.</span>
                    <input type="text" value={ws.stateField} onChange={e => setPolicyWrites(ww => ww.map((w, ii) => ii === i ? { ...w, stateField: e.target.value } : w))} placeholder="field" className={`${inputClass} !w-32 !h-8 !text-xs`} />
                    <span className="text-xs text-slate-500 shrink-0">← context.</span>
                    <input type="text" value={ws.contextField} onChange={e => setPolicyWrites(ww => ww.map((w, ii) => ii === i ? { ...w, contextField: e.target.value } : w))} placeholder="field" className={`${inputClass} !w-32 !h-8 !text-xs`} />
                    <button type="button" className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600" onClick={() => setPolicyWrites(ww => ww.filter((_, ii) => ii !== i))}>
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </FeatureDialog>

      {/* Confirm */}
      <ConfirmDialog
        open={confirmDialog.open}
        onClose={() => setConfirmDialog(d => ({ ...d, open: false }))}
        onConfirm={confirmDialog.onConfirm}
        title={confirmDialog.title}
        description={confirmDialog.description}
        variant="danger"
        confirmText="Xác nhận"
      />
    </>
  )
}

// ═══════════════════════════════════════════════════════════
// Tab 2 — Cấp số (num-generate)
// ═══════════════════════════════════════════════════════════

function GenerateTab({ refreshKey, refresh }: { refreshKey: number; refresh: () => void }) {
  const templates = useMemo(() => getTemplates().filter(t => t.isActive), [refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps
  const [selectedKey, setSelectedKey] = useState('')
  const [partition, setPartition] = useState('')
  const [contextRows, setContextRows] = useState<{ key: string; value: string }[]>([])
  const [result, setResult] = useState<{ counter: number; formattedValue: string; periodKey: string; partition: string; timestamp: string } | null>(null)
  const [error, setError] = useState('')

  const addContextRow = () => setContextRows(r => [...r, { key: '', value: '' }])
  const removeContextRow = (i: number) => setContextRows(r => r.filter((_, idx) => idx !== i))
  const updateContextRow = (i: number, field: 'key' | 'value', val: string) => setContextRows(r => r.map((row, idx) => idx === i ? { ...row, [field]: val } : row))

  const generate = () => {
    if (!selectedKey) { notify.error('Chọn mẫu số'); return }
    const ctx: Record<string, string> = {}
    for (const row of contextRows) {
      if (row.key.trim()) ctx[row.key.trim()] = row.value
    }
    const r = generateNext(selectedKey, partition.trim() || undefined, Object.keys(ctx).length > 0 ? ctx : undefined)
    if (typeof r === 'string') { setError(r); setResult(null); notify.error(r); return }
    setResult(r)
    setError('')
    refresh()
    notify.success(`Đã cấp số: ${r.formattedValue}`)
  }

  return (
    <div className="flex gap-4" style={{ minHeight: 400 }}>
      {/* Left: form */}
      <div className="w-[420px] shrink-0 overflow-hidden rounded-lg border border-slate-200 bg-white">
        <div className="border-b border-slate-200 px-4 py-3">
          <h3 className="text-sm font-semibold text-slate-700">Cấp số mới</h3>
        </div>
        <div className="flex flex-col gap-4 px-4 py-3">
          <div>
            <label className={labelClass}>Mẫu số *</label>
            <select value={selectedKey} onChange={e => setSelectedKey(e.target.value)} className={selectClass}>
              <option value="">— Chọn —</option>
              {templates.map(t => <option key={t.id} value={t.key}>{t.key} — {t.description}</option>)}
            </select>
          </div>
          {selectedKey && (
            <div className="rounded-lg bg-slate-50 px-3 py-2 text-xs">
              <span className="text-slate-500">Preview: </span>
              <code className="text-teal-700">{formatPreview(
                templates.find(t => t.key === selectedKey)?.format ?? '',
                Object.fromEntries(contextRows.filter(r => r.key.trim()).map(r => [r.key.trim(), r.value || '…']))
              )}</code>
            </div>
          )}
          {selectedKey && (() => {
            const pol = getPolicy(selectedKey)
            return pol ? (
              <div className="rounded-lg bg-amber-50 border border-amber-200 px-3 py-2 text-xs text-amber-700">
                <div className="flex items-center gap-1 font-medium mb-1"><Shield className="h-3 w-3" /> Hook đang hoạt động</div>
                {pol.guards.map((g, i) => (
                  <div key={i}>Guard: state.{g.stateField} {opLabel(g.op)} context.{g.contextField} — {g.label}</div>
                ))}
                <p className="mt-1 text-amber-600">Truyền đúng context field để guard hoạt động</p>
              </div>
            ) : null
          })()}
          <div>
            <label className={labelClass}>Đơn vị (partition)</label>
            <input type="text" value={partition} onChange={e => setPartition(e.target.value)} placeholder="VD: HN, SG (để trống = dãy chung)" className={inputClass} />
          </div>
          <div>
            <div className="flex items-center justify-between mb-1">
              <label className="text-sm font-medium text-slate-700">Thông tin đi kèm (context)</label>
              <button type="button" className="inline-flex items-center gap-1 text-xs text-teal-600 hover:text-teal-800" onClick={addContextRow}>
                <Plus className="h-3 w-3" /> Thêm
              </button>
            </div>
            {contextRows.length === 0 ? (
              <p className="text-xs text-slate-400">Chưa có. Bấm "Thêm" để truyền thêm giá trị.</p>
            ) : (
              <div className="space-y-2">
                {contextRows.map((row, i) => (
                  <div key={i} className="flex items-center gap-2">
                    <input type="text" value={row.key} onChange={e => updateContextRow(i, 'key', e.target.value)} placeholder="Key" className={`${inputClass} !w-36`} />
                    <input type="text" value={row.value} onChange={e => updateContextRow(i, 'value', e.target.value)} placeholder="Value" className={`${inputClass} flex-1`} />
                    <button type="button" className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600" onClick={() => removeContextRow(i)}>
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                ))}
              </div>
            )}
          </div>
          <Button
            unstyled
            className="inline-flex h-10 w-full items-center justify-center gap-2 rounded-lg bg-teal-600 text-sm font-semibold text-white shadow-sm hover:bg-teal-700"
            onClick={generate}
          >
            <Play className="h-4 w-4" /> Cấp số
          </Button>
        </div>
      </div>

      {/* Right: result */}
      <div className="flex-1 overflow-hidden rounded-lg border border-slate-200 bg-white">
        <div className="border-b border-slate-200 px-4 py-3">
          <h3 className="text-sm font-semibold text-slate-700">Kết quả</h3>
        </div>
        <div className="flex h-[340px] items-center justify-center px-4">
          {error ? (
            <div className="rounded-lg bg-red-50 p-4 text-center text-sm text-red-700">{error}</div>
          ) : result ? (
            <div className="text-center space-y-3">
              <div className="rounded-xl bg-teal-50 px-8 py-5 border border-teal-200">
                <p className="text-3xl font-bold text-teal-700 font-mono">{result.formattedValue}</p>
              </div>
              <div className="grid grid-cols-2 gap-x-6 gap-y-1 text-sm text-slate-600">
                <div>Counter: <strong>{result.counter}</strong></div>
                <div>Period: <strong>{result.periodKey || '(không reset)'}</strong></div>
                <div>Partition: <strong>{result.partition || '(chung)'}</strong></div>
                <div>Thời điểm: <strong>{new Date(result.timestamp).toLocaleTimeString('vi-VN')}</strong></div>
              </div>
            </div>
          ) : (
            <p className="text-sm text-slate-400">Chọn mẫu số và bấm "Cấp số" để xem kết quả</p>
          )}
        </div>
      </div>
    </div>
  )
}

// ═══════════════════════════════════════════════════════════
// Tab 3 — Lịch sử (num-history)
// ═══════════════════════════════════════════════════════════

function HistoryTab({ refreshKey, refresh }: { refreshKey: number; refresh: () => void }) {
  const templates = useMemo(() => getTemplates().filter(t => t.historyEnabled), [refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps
  const [selectedTplId, setSelectedTplId] = useState('')
  const [statusFilter, setStatusFilter] = useState<HistoryFilter['status']>('active')
  const [searchField, setSearchField] = useState('')
  const [searchValue, setSearchValue] = useState('')
  const [searchResults, setSearchResults] = useState<NumberingHistory[] | null>(null)
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')

  const history = useMemo(() => {
    if (!selectedTplId) return []
    let rows = getHistory(selectedTplId, { status: statusFilter })
    if (dateFrom) rows = rows.filter(h => h.generatedAt >= dateFrom)
    if (dateTo) rows = rows.filter(h => h.generatedAt <= dateTo + 'T23:59:59Z')
    return rows
  }, [selectedTplId, statusFilter, dateFrom, dateTo, refreshKey]) // eslint-disable-line react-hooks/exhaustive-deps

  const displayRows = searchResults ?? history

  const doSearch = () => {
    if (!selectedTplId || !searchField.trim() || !searchValue.trim()) { notify.error('Nhập tên trường và giá trị để tìm'); return }
    const results = findByContext(selectedTplId, searchField.trim(), searchValue.trim())
    setSearchResults(results)
    if (results.length === 0) notify.info('Không tìm thấy bản ghi nào')
  }

  const clearSearch = () => { setSearchResults(null); setSearchField(''); setSearchValue('') }

  const [confirmDelete, setConfirmDelete] = useState<{ open: boolean; row: NumberingHistory | null }>({ open: false, row: null })

  const doSoftDelete = () => {
    if (!confirmDelete.row) return
    softDeleteHistory(confirmDelete.row.id)
    notify.success(`Đã xoá mềm bản ghi #${confirmDelete.row.id}`)
    setConfirmDelete({ open: false, row: null })
    setSearchResults(null)
    refresh()
  }

  return (
    <>
      <div className="rounded-lg border border-slate-200 bg-white" style={{ minHeight: 480 }}>
        <div className="flex items-center gap-4 border-b border-slate-200 px-4 py-3 flex-wrap">
          <div className="flex items-center gap-2">
            <label className="text-sm font-medium text-slate-600">Mẫu:</label>
            <select value={selectedTplId} onChange={e => { setSelectedTplId(e.target.value); setSearchResults(null) }} className="h-9 w-48 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-teal-600">
              <option value="">— Chọn —</option>
              {templates.map(t => <option key={t.id} value={t.id}>{t.key}</option>)}
            </select>
          </div>
          <div className="flex items-center gap-2">
            <label className="text-sm font-medium text-slate-600">Trạng thái:</label>
            <select value={statusFilter} onChange={e => { setStatusFilter(e.target.value as HistoryFilter['status']); setSearchResults(null) }} className="h-9 w-32 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-teal-600">
              <option value="active">Còn</option>
              <option value="deleted">Đã xoá</option>
              <option value="all">Tất cả</option>
            </select>
          </div>
          <div className="flex items-center gap-2">
            <label className="text-sm font-medium text-slate-600">Từ:</label>
            <input type="date" value={dateFrom} onChange={e => { setDateFrom(e.target.value); setSearchResults(null) }} className="h-9 rounded-lg border border-slate-300 bg-white px-2 text-sm text-slate-800 outline-none focus:border-teal-600" />
            <label className="text-sm font-medium text-slate-600">Đến:</label>
            <input type="date" value={dateTo} onChange={e => { setDateTo(e.target.value); setSearchResults(null) }} className="h-9 rounded-lg border border-slate-300 bg-white px-2 text-sm text-slate-800 outline-none focus:border-teal-600" />
          </div>
          <div className="flex items-center gap-2 ml-auto">
            <input type="text" value={searchField} onChange={e => setSearchField(e.target.value)} placeholder="Tên trường" className="h-9 w-28 rounded-lg border border-slate-300 bg-white px-3 text-sm outline-none focus:border-teal-600" />
            <input type="text" value={searchValue} onChange={e => setSearchValue(e.target.value)} placeholder="Giá trị" className="h-9 w-36 rounded-lg border border-slate-300 bg-white px-3 text-sm outline-none focus:border-teal-600" />
            <Button unstyled className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm hover:bg-teal-700" onClick={doSearch}>
              <Search className="h-3.5 w-3.5" /> Tìm
            </Button>
            {searchResults && (
              <Button unstyled className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 text-xs font-medium text-slate-700 shadow-sm hover:bg-slate-50" onClick={clearSearch}>
                <X className="h-3.5 w-3.5" /> Xoá tìm
              </Button>
            )}
          </div>
        </div>

        {!selectedTplId ? (
          <div className="flex h-[400px] items-center justify-center text-sm text-slate-400">
            Chọn mẫu số (có bật lịch sử) để xem
          </div>
        ) : displayRows.length === 0 ? (
          <div className="flex h-[400px] items-center justify-center text-sm text-slate-400">
            {searchResults ? 'Không tìm thấy bản ghi nào' : 'Chưa có lịch sử'}
          </div>
        ) : (
          <div className="max-h-[440px] overflow-auto">
            <table className="w-full text-sm">
              <thead className="sticky top-0 z-10 bg-slate-50 text-left">
                <tr className="border-b border-slate-200">
                  <th className="px-3 py-2 font-medium text-slate-600" style={{ width: 50 }}>#</th>
                  <th className="px-3 py-2 font-medium text-slate-600" style={{ width: 70 }}>Counter</th>
                  <th className="px-3 py-2 font-medium text-slate-600">Chuỗi format</th>
                  <th className="px-3 py-2 font-medium text-slate-600">Partition</th>
                  <th className="px-3 py-2 font-medium text-slate-600">Thời điểm</th>
                  <th className="px-3 py-2 font-medium text-slate-600" style={{ minWidth: 200 }}>Context</th>
                  <th className="px-3 py-2 font-medium text-slate-600" style={{ width: 90 }}>Trạng thái</th>
                  <th className="px-3 py-2 font-medium text-slate-600" style={{ width: 50 }}></th>
                </tr>
              </thead>
              <tbody>
                {displayRows.map(row => (
                  <tr key={row.id} className={`border-b border-slate-100 transition-colors hover:bg-slate-50 ${row.isDeleted ? 'opacity-50' : ''}`}>
                    <td className="px-3 py-2 text-xs text-slate-400">{row.id}</td>
                    <td className="px-3 py-2 font-mono font-semibold">{row.counter}</td>
                    <td className="px-3 py-2"><code className="rounded bg-slate-100 px-1.5 py-0.5 text-xs">{row.formattedValue}</code></td>
                    <td className="px-3 py-2 text-xs text-slate-500">{row.partitionKey || '(chung)'}</td>
                    <td className="px-3 py-2 text-xs text-slate-500">{new Date(row.generatedAt).toLocaleString('vi-VN')}</td>
                    <td className="px-3 py-2">
                      <div className="flex flex-wrap gap-1">
                        {Object.entries(row.contextJson).map(([k, v]) => (
                          <span key={k} className="inline-flex items-center rounded bg-blue-50 px-1.5 py-0.5 text-[10px] text-blue-700">
                            {k}={typeof v === 'string' && v.length > 12 ? v.slice(0, 12) + '…' : v}
                          </span>
                        ))}
                      </div>
                    </td>
                    <td className="px-3 py-2">
                      {row.isDeleted
                        ? <Tag value="Đã xoá" severity="danger" className="text-[10px]" />
                        : <Tag value="Còn" severity="success" className="text-[10px]" />}
                    </td>
                    <td className="px-3 py-2">
                      {!row.isDeleted && (
                        <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600" title="Xoá mềm" onClick={() => setConfirmDelete({ open: true, row })}>
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <ConfirmDialog
        open={confirmDelete.open}
        onClose={() => setConfirmDelete({ open: false, row: null })}
        onConfirm={doSoftDelete}
        title="Xoá mềm bản ghi"
        description={`Xoá mềm bản ghi lịch sử #${confirmDelete.row?.id} (counter ${confirmDelete.row?.counter})?`}
        variant="danger"
        confirmText="Xoá mềm"
      />
    </>
  )
}
