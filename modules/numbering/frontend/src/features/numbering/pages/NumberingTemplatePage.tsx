/**
 * NUM Template Management — list + detail + CRUD + sequences + set counter.
 * FR: NUM-FR-001..007
 * UC: NUM-UC-001, NUM-UC-002
 */

import { useState, useCallback, useEffect } from 'react'
import {
  PageHeader,
  ConfirmDialog,
  FeatureDialog,
  Tag,
  notify,
  getErrorMessage,
} from '@platform/core'
import {
  listTemplates,
  getTemplateDetail,
  createTemplate,
  updateTemplate,
  toggleTemplate,
  setCounter,
} from '../../../services/numbering'
import type {
  NumberingTemplate,
  NumberingTemplateDetail,
  NumberingSequence,
  ResetCycle,
} from '../../../types'

const labelClass = 'block text-sm font-medium text-slate-700 mb-1'
const inputClass =
  'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500'
const selectClass =
  'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50'
const checkboxClass = 'h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500'

const RESET_OPTIONS: { label: string; value: ResetCycle }[] = [
  { label: 'Không reset', value: 'none' },
  { label: 'Theo năm', value: 'yearly' },
  { label: 'Theo quý', value: 'quarterly' },
  { label: 'Theo tháng', value: 'monthly' },
]

export function NumberingTemplatePage() {
  const [templates, setTemplates] = useState<NumberingTemplate[]>([])
  const [loading, setLoading] = useState(false)
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [detail, setDetail] = useState<NumberingTemplateDetail | null>(null)

  // Template dialog
  const [tplOpen, setTplOpen] = useState(false)
  const [tplMode, setTplMode] = useState<'create' | 'edit'>('create')
  const [tplForm, setTplForm] = useState({ key: '', format: '', resetCycle: 'none' as ResetCycle, step: 1, historyEnabled: false, description: '' })

  // Set counter dialog
  const [counterOpen, setCounterOpen] = useState(false)
  const [counterSeq, setCounterSeq] = useState<NumberingSequence | null>(null)
  const [counterValue, setCounterValue] = useState(0)
  const [counterForce, setCounterForce] = useState(false)

  // Toggle confirm
  const [toggleConfirm, setToggleConfirm] = useState<{ open: boolean; tpl: NumberingTemplate | null }>({ open: false, tpl: null })

  const refresh = useCallback(async () => {
    setLoading(true)
    try {
      const result = await listTemplates({ page: 1, size: 100 })
      setTemplates(result.items)
    } catch (err) {
      notify.error(getErrorMessage(err, 'Không tải được danh sách mẫu số'))
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => { refresh() }, [refresh])

  useEffect(() => {
    if (!selectedId) { setDetail(null); return }
    getTemplateDetail(selectedId).then(setDetail).catch(err => notify.error(getErrorMessage(err, 'Không tải được chi tiết mẫu số')))
  }, [selectedId])

  const openCreate = () => {
    setTplMode('create')
    setTplForm({ key: '', format: '', resetCycle: 'none', step: 1, historyEnabled: false, description: '' })
    setTplOpen(true)
  }

  const openEdit = (tpl: NumberingTemplate) => {
    setTplMode('edit')
    setTplForm({ key: tpl.key, format: tpl.format, resetCycle: tpl.resetCycle, step: tpl.step, historyEnabled: tpl.historyEnabled, description: tpl.description })
    setSelectedId(tpl.id)
    setTplOpen(true)
  }

  const saveTpl = async () => {
    try {
      if (tplMode === 'create') {
        await createTemplate({ key: tplForm.key, format: tplForm.format, resetCycle: tplForm.resetCycle, step: tplForm.step, historyEnabled: tplForm.historyEnabled, description: tplForm.description })
        notify.success(`Đã tạo mẫu "${tplForm.key}"`)
      } else if (selectedId) {
        await updateTemplate(selectedId, { format: tplForm.format, resetCycle: tplForm.resetCycle, step: tplForm.step, historyEnabled: tplForm.historyEnabled, description: tplForm.description })
        notify.success('Đã cập nhật mẫu')
      }
      setTplOpen(false)
      await refresh()
      if (selectedId) setDetail(await getTemplateDetail(selectedId))
    } catch (err) {
      notify.error(getErrorMessage(err, 'Lỗi khi lưu mẫu số'))
    }
  }

  const doToggle = async () => {
    if (!toggleConfirm.tpl) return
    try {
      await toggleTemplate(toggleConfirm.tpl.id)
      notify.success(`Đã ${toggleConfirm.tpl.isActive ? 'vô hiệu hoá' : 'kích hoạt'} mẫu "${toggleConfirm.tpl.key}"`)
      setToggleConfirm({ open: false, tpl: null })
      await refresh()
      if (selectedId) setDetail(await getTemplateDetail(selectedId))
    } catch (err) {
      notify.error(getErrorMessage(err, 'Lỗi khi đổi trạng thái'))
    }
  }

  const openSetCounter = (seq: NumberingSequence) => {
    setCounterSeq(seq)
    setCounterValue(seq.counter)
    setCounterForce(false)
    setCounterOpen(true)
  }

  const saveCounter = async () => {
    if (!counterSeq || !detail) return
    try {
      await setCounter({ templateKey: detail.key, periodKey: counterSeq.periodKey || undefined, partition: counterSeq.partitionKey || undefined, value: counterValue, force: counterForce })
      notify.success(`Counter đã cập nhật thành ${counterValue}`)
      setCounterOpen(false)
      setDetail(await getTemplateDetail(detail.id))
    } catch (err) {
      notify.error(getErrorMessage(err, 'Lỗi khi đặt lại counter'))
    }
  }

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Mẫu số"
        description="Quản lý mẫu số và chuỗi — module NUM"
      />

      <div className="flex gap-4" style={{ minHeight: 480 }}>
        {/* Left: template list */}
        <div className="w-[340px] shrink-0 overflow-hidden rounded-lg border border-slate-200 bg-white">
          <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
            <h3 className="text-sm font-semibold text-slate-700">Mẫu số</h3>
            <button type="button" className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm hover:bg-teal-700" onClick={openCreate}>
              + Tạo mới
            </button>
          </div>
          <div className="max-h-[440px] overflow-y-auto">
            {loading && templates.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-slate-400">Đang tải...</div>
            ) : templates.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-slate-400">Chưa có mẫu số</div>
            ) : templates.map(tpl => (
              <div
                key={tpl.id}
                className={`flex cursor-pointer items-center justify-between border-b border-slate-100 px-4 py-2.5 transition-colors hover:bg-slate-50 ${selectedId === tpl.id ? 'bg-teal-50 border-l-2 border-l-teal-500' : ''}`}
                onClick={() => setSelectedId(tpl.id)}
              >
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2">
                    <span className="shrink-0 text-slate-400 text-xs">#</span>
                    <span className="truncate text-sm font-medium text-slate-800">{tpl.key}</span>
                  </div>
                  <div className="mt-0.5 flex items-center gap-1.5">
                    <span className="text-xs text-slate-400 truncate">{tpl.format}</span>
                    {!tpl.isActive && <Tag value="Vô hiệu" severity="danger" className="text-[10px]" />}
                    {tpl.historyEnabled && <Tag value="Lịch sử" severity="info" className="text-[10px]" />}
                  </div>
                </div>
                <div className="flex shrink-0 gap-0.5">
                  <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700 text-xs" title="Sửa" onClick={e => { e.stopPropagation(); openEdit(tpl) }}>✎</button>
                  <button type="button" className={`inline-flex h-7 w-7 items-center justify-center rounded text-xs ${tpl.isActive ? 'text-slate-400 hover:bg-red-50 hover:text-red-600' : 'text-green-500 hover:bg-green-50 hover:text-green-700'}`} title={tpl.isActive ? 'Vô hiệu hoá' : 'Kích hoạt'} onClick={e => { e.stopPropagation(); setToggleConfirm({ open: true, tpl }) }}>⏻</button>
                </div>
              </div>
            ))}
          </div>
        </div>

        {/* Right: detail + sequences */}
        <div className="flex-1 overflow-hidden rounded-lg border border-slate-200 bg-white">
          {detail ? (
            <>
              <div className="border-b border-slate-200 px-4 py-3">
                <h3 className="text-sm font-semibold text-slate-700">Chi tiết — {detail.key}</h3>
              </div>
              <div className="px-4 py-3 space-y-3 text-sm">
                <div className="grid grid-cols-2 gap-x-6 gap-y-2">
                  <div><span className="text-slate-500">Format:</span> <code className="ml-1 rounded bg-slate-100 px-1.5 py-0.5 text-xs">{detail.format}</code></div>
                  <div><span className="text-slate-500">Reset:</span> <span className="ml-1">{RESET_OPTIONS.find(o => o.value === detail.resetCycle)?.label}</span></div>
                  <div><span className="text-slate-500">Bước nhảy:</span> <span className="ml-1">{detail.step}</span></div>
                  <div><span className="text-slate-500">Lịch sử:</span> <span className="ml-1">{detail.historyEnabled ? 'Bật' : 'Tắt'}</span></div>
                  <div className="col-span-2"><span className="text-slate-500">Mô tả:</span> <span className="ml-1">{detail.description || '—'}</span></div>
                </div>

                <div className="pt-2">
                  <h4 className="text-xs font-semibold uppercase tracking-wide text-slate-500 mb-2">Chuỗi đang chạy</h4>
                  {detail.sequences.length === 0 ? (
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
                        {detail.sequences.map(seq => (
                          <tr key={seq.id} className="border-b border-slate-100 hover:bg-slate-50">
                            <td className="px-3 py-2">{seq.periodKey || '—'}</td>
                            <td className="px-3 py-2">{seq.partitionKey || '(chung)'}</td>
                            <td className="px-3 py-2 text-right font-mono font-semibold">{seq.counter}</td>
                            <td className="px-3 py-2 text-xs text-slate-500">{seq.lastGeneratedAt ? new Date(seq.lastGeneratedAt).toLocaleString('vi-VN') : '—'}</td>
                            <td className="px-3 py-2">
                              {Object.keys(seq.state).length > 0 ? (
                                <div className="flex flex-wrap gap-1">
                                  {Object.entries(seq.state).map(([k, v]) => (
                                    <span key={k} className="inline-flex items-center rounded bg-violet-50 px-1.5 py-0.5 text-[10px] text-violet-700">{k}={v}</span>
                                  ))}
                                </div>
                              ) : <span className="text-xs text-slate-300">—</span>}
                            </td>
                            <td className="px-3 py-2">
                              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700 text-xs" title="Đặt lại counter" onClick={() => openSetCounter(seq)}>⚙</button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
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
        open={tplOpen} onClose={() => setTplOpen(false)}
        title={tplMode === 'create' ? 'Tạo mẫu số' : `Sửa mẫu — ${detail?.key}`}
        description="Mỗi mẫu quy định format, chu kỳ reset, bước nhảy"
        onSubmit={e => { e.preventDefault(); saveTpl() }}
        submitLabel={tplMode === 'create' ? 'Tạo' : 'Lưu'}
        size="md"
      >
        <div className="flex flex-col gap-4">
          <div>
            <label className={labelClass}>Khoá *</label>
            <input type="text" value={tplForm.key} onChange={e => setTplForm(f => ({ ...f, key: e.target.value }))} disabled={tplMode === 'edit'} placeholder="VD: INVOICE" className={`${inputClass} uppercase`} />
          </div>
          <div>
            <label className={labelClass}>Format *</label>
            <input type="text" value={tplForm.format} onChange={e => setTplForm(f => ({ ...f, format: e.target.value }))} placeholder="VD: HD-{YYYY}-{SEQ:5}" className={inputClass} />
            <p className="mt-1 text-xs text-slate-400">Placeholder: {'{SEQ:N}'}, {'{YYYY}'}, {'{YY}'}, {'{MM}'}, {'{DD}'}, {'{QQ}'} + tuỳ biến</p>
          </div>
          <div>
            <label className={labelClass}>Chu kỳ reset</label>
            <select value={tplForm.resetCycle} onChange={e => setTplForm(f => ({ ...f, resetCycle: e.target.value as ResetCycle }))} className={selectClass}>
              {RESET_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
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
        open={counterOpen} onClose={() => setCounterOpen(false)}
        title={`Đặt lại counter — ${counterSeq?.partitionKey || '(chung)'} / ${counterSeq?.periodKey || '—'}`}
        description={`Counter hiện tại: ${counterSeq?.counter ?? 0}`}
        onSubmit={e => { e.preventDefault(); saveCounter() }}
        submitLabel="Lưu" size="sm"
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

      {/* Toggle confirm */}
      <ConfirmDialog
        open={toggleConfirm.open}
        onClose={() => setToggleConfirm({ open: false, tpl: null })}
        onConfirm={doToggle}
        title={toggleConfirm.tpl?.isActive ? 'Vô hiệu hoá mẫu' : 'Kích hoạt mẫu'}
        description={`${toggleConfirm.tpl?.isActive ? 'Vô hiệu hoá' : 'Kích hoạt'} mẫu "${toggleConfirm.tpl?.key}"?`}
        variant="danger"
        confirmText="Xác nhận"
      />
    </div>
  )
}
