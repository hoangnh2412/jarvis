/**
 * NUM History — list + context search + soft delete.
 * FR: NUM-FR-201..204
 * UC: NUM-UC-201, NUM-UC-202
 */

import { useState, useCallback, useEffect } from 'react'
import {
  PageHeader,
  ConfirmDialog,
  Tag,
  notify,
  getErrorMessage,
} from '@platform/core'
import {
  listTemplates,
  listHistory,
  searchHistory,
  softDeleteHistory,
} from '../../../services/numbering'
import type { NumberingTemplate, NumberingHistory } from '../../../types'

export function NumberingHistoryPage() {
  const [templates, setTemplates] = useState<NumberingTemplate[]>([])
  const [selectedTplId, setSelectedTplId] = useState('')
  const [statusFilter, setStatusFilter] = useState<'active' | 'deleted' | 'all'>('active')
  const [dateFrom, setDateFrom] = useState('')
  const [dateTo, setDateTo] = useState('')
  const [rows, setRows] = useState<NumberingHistory[]>([])
  const [loading, setLoading] = useState(false)

  // Search
  const [searchField, setSearchField] = useState('')
  const [searchValue, setSearchValue] = useState('')
  const [searchResults, setSearchResults] = useState<NumberingHistory[] | null>(null)

  // Delete confirm
  const [deleteConfirm, setDeleteConfirm] = useState<{ open: boolean; row: NumberingHistory | null }>({ open: false, row: null })

  useEffect(() => {
    listTemplates({ page: 1, size: 100 })
      .then(r => setTemplates(r.items.filter(t => t.historyEnabled)))
      .catch(err => notify.error(getErrorMessage(err, 'Không tải được danh sách mẫu')))
  }, [])

  const refreshHistory = useCallback(async () => {
    if (!selectedTplId) { setRows([]); return }
    setLoading(true)
    try {
      const r = await listHistory({
        templateId: selectedTplId,
        status: statusFilter,
        from: dateFrom || undefined,
        to: dateTo || undefined,
        page: 1,
        size: 100,
      })
      setRows(r.items)
    } catch (err) {
      notify.error(getErrorMessage(err, 'Không tải được lịch sử'))
    } finally {
      setLoading(false)
    }
  }, [selectedTplId, statusFilter, dateFrom, dateTo])

  useEffect(() => { refreshHistory() }, [refreshHistory])

  const doSearch = async () => {
    if (!selectedTplId || !searchField.trim() || !searchValue.trim()) {
      notify.error('Nhập tên trường và giá trị để tìm')
      return
    }
    try {
      const results = await searchHistory({ templateId: selectedTplId, contextField: searchField.trim(), contextValue: searchValue.trim() })
      setSearchResults(results)
      if (results.length === 0) notify.info('Không tìm thấy bản ghi nào')
    } catch (err) {
      notify.error(getErrorMessage(err, 'Lỗi tra cứu'))
    }
  }

  const clearSearch = () => {
    setSearchResults(null)
    setSearchField('')
    setSearchValue('')
  }

  const doSoftDelete = async () => {
    if (!deleteConfirm.row) return
    try {
      await softDeleteHistory(deleteConfirm.row.id)
      notify.success(`Đã xoá mềm bản ghi #${deleteConfirm.row.id}`)
      setDeleteConfirm({ open: false, row: null })
      setSearchResults(null)
      await refreshHistory()
    } catch (err) {
      notify.error(getErrorMessage(err, 'Lỗi khi xoá mềm'))
    }
  }

  const displayRows = searchResults ?? rows

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Lịch sử sinh số"
        description="Tra cứu và quản lý lịch sử cấp số — module NUM"
      />

      <div className="rounded-lg border border-slate-200 bg-white" style={{ minHeight: 480 }}>
        {/* Filters */}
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
            <select value={statusFilter} onChange={e => { setStatusFilter(e.target.value as 'active' | 'deleted' | 'all'); setSearchResults(null) }} className="h-9 w-32 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-teal-600">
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
            <button type="button" className="inline-flex h-9 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm hover:bg-teal-700" onClick={doSearch}>
              🔍 Tìm
            </button>
            {searchResults && (
              <button type="button" className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 text-xs font-medium text-slate-700 shadow-sm hover:bg-slate-50" onClick={clearSearch}>
                ✕ Xoá tìm
              </button>
            )}
          </div>
        </div>

        {/* Table */}
        {!selectedTplId ? (
          <div className="flex h-[400px] items-center justify-center text-sm text-slate-400">
            Chọn mẫu số (có bật lịch sử) để xem
          </div>
        ) : loading ? (
          <div className="flex h-[400px] items-center justify-center text-sm text-slate-400">Đang tải...</div>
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
                        <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600 text-xs" title="Xoá mềm" onClick={() => setDeleteConfirm({ open: true, row })}>🗑</button>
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
        open={deleteConfirm.open}
        onClose={() => setDeleteConfirm({ open: false, row: null })}
        onConfirm={doSoftDelete}
        title="Xoá mềm bản ghi"
        description={`Xoá mềm bản ghi lịch sử #${deleteConfirm.row?.id} (counter ${deleteConfirm.row?.counter})?`}
        variant="danger"
        confirmText="Xoá mềm"
      />
    </div>
  )
}
