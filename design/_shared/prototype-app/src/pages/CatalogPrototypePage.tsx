/**
 * Prototype module Catalog (CAT)
 *
 * UC: CAT-UC-001 (xem effective), CAT-UC-002 (tạo nhóm), CAT-UC-003 (tạo mục),
 *     CAT-UC-004 (sửa mục), CAT-UC-005 (override), CAT-UC-006 (ẩn/vô hiệu hoá),
 *     CAT-UC-007 (revert override), CAT-UC-008 (xoá), CAT-UC-009 (phân cấp cha-con)
 *
 * FR: CAT-FR-001 (CRUD nhóm), CAT-FR-002 (CRUD mục), CAT-FR-003 (truy vấn effective),
 *     CAT-FR-004 (override), CAT-FR-005 (ẩn/vô hiệu hoá), CAT-FR-006 (revert),
 *     CAT-FR-007 (xoá), CAT-FR-008 (inter-group), CAT-FR-009 (intra-group),
 *     CAT-FR-010 (seed), CAT-FR-011 (kiểm tra sử dụng)
 */

import { useState, useCallback, useMemo, useEffect } from 'react'
import {
  PageHeader,
  ConfirmDialog,
  FeatureDialog,
  Tag,
  notify,
} from '@platform/core'
import { Button } from 'primereact/button'
import {
  ChevronDown,
  ChevronRight,
  Copy,
  EyeOff,
  Pencil,
  Plus,
  RotateCcw,
  Trash2,
  Undo2,
  Palette,
} from 'lucide-react'
import {
  computeEffectiveGroups,
  computeEffectiveItems,
  buildItemTree,
  createGroup,
  updateGroup,
  deleteGroup,
  createItem,
  updateItem,
  overrideItem,
  hideItem,
  revertOverride,
  deleteItem,
  resetStore,
  scopeLabel,
  getExtension,
  getExtensionsForGroup,
  setExtension,
  EXTENSION_GROUPS,
  ALLOWED_ICONS,
  ALLOWED_COLORS,
  type Scope,
  type EffectiveGroup,
  type EffectiveItem,
  type CatalogTreeNode,
  type CatalogItemExtension,
} from './catalog/mock'

// ─── Styles ─────────────────────────────────────────────────

const labelClass = 'block text-sm font-medium text-slate-700 mb-1'
const inputClass = 'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-500'
const selectClass = 'w-full h-10 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50'
const checkboxClass = 'h-4 w-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500'

// ─── Scope options ──────────────────────────────────────────

const SCOPE_OPTIONS: { label: string; value: Scope }[] = [
  { label: 'System', value: 'system' },
  { label: 'Tenant', value: 'tenant' },
  { label: 'Org', value: 'org' },
]

// ─── Component ──────────────────────────────────────────────

export function CatalogPrototypePage() {
  // State
  const [scope, setScope] = useState<Scope>('org')
  const [selectedGroup, setSelectedGroup] = useState<EffectiveGroup | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)

  // Dialogs
  const [groupDialogVisible, setGroupDialogVisible] = useState(false)
  const [groupDialogMode, setGroupDialogMode] = useState<'create' | 'edit'>('create')
  const [editingGroup, setEditingGroup] = useState<EffectiveGroup | null>(null)
  const [groupForm, setGroupForm] = useState({ code: '', name: '', parentGroupCode: '' as string, sortOrder: 0 })

  const [itemDialogVisible, setItemDialogVisible] = useState(false)
  const [itemDialogMode, setItemDialogMode] = useState<'create' | 'edit'>('create')
  const [editingItem, setEditingItem] = useState<EffectiveItem | null>(null)
  const [itemForm, setItemForm] = useState({ code: '', name: '', parentInGroupItemId: '' as string, sortOrder: 0, isActive: true })

  const [overrideDialogVisible, setOverrideDialogVisible] = useState(false)
  const [overridingItem, setOverridingItem] = useState<EffectiveItem | null>(null)
  const [overrideForm, setOverrideForm] = useState({ name: '', parentInGroupItemId: '' as string, sortOrder: 0, isActive: true, isHidden: false })

  const [confirmDialog, setConfirmDialog] = useState<{ open: boolean; title: string; description: string; variant: 'danger' | 'primary'; confirmText: string; onConfirm: () => void }>({
    open: false, title: '', description: '', variant: 'danger', confirmText: 'Xác nhận', onConfirm: () => {},
  })

  const [resetConfirmOpen, setResetConfirmOpen] = useState(false)

  // Extension dialog (D5, CAT-BR-031 — satellite data)
  const [extDialogVisible, setExtDialogVisible] = useState(false)
  const [extItem, setExtItem] = useState<EffectiveItem | null>(null)
  const [extForm, setExtForm] = useState({ icon: 'circle', color: '#64748b' })

  const refresh = useCallback(() => setRefreshKey(k => k + 1), [])

  // Computed data
  const effectiveGroups = useMemo(
    () => computeEffectiveGroups(scope),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [scope, refreshKey],
  )

  const effectiveItems = useMemo(
    () => (selectedGroup ? computeEffectiveItems(selectedGroup.code, scope) : []),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [selectedGroup, scope, refreshKey],
  )

  const treeNodes = useMemo(() => buildItemTree(effectiveItems), [effectiveItems])

  // Extension data for current group (satellite — D5)
  const extensionConfig = selectedGroup ? EXTENSION_GROUPS[selectedGroup.code] : undefined
  const extensionMap = useMemo(
    () => (selectedGroup && extensionConfig ? getExtensionsForGroup(selectedGroup.code, scope) : new Map<string, CatalogItemExtension>()),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [selectedGroup, scope, refreshKey, extensionConfig],
  )

  // Re-select group after refresh
  useEffect(() => {
    if (selectedGroup) {
      const updated = effectiveGroups.find(g => g.code === selectedGroup.code)
      if (updated) setSelectedGroup(updated)
      else setSelectedGroup(null)
    }
  }, [effectiveGroups, selectedGroup])

  // ── Group actions ───────────────────────────────────────

  const openCreateGroup = () => {
    setGroupDialogMode('create')
    setEditingGroup(null)
    setGroupForm({ code: '', name: '', parentGroupCode: '', sortOrder: effectiveGroups.length + 1 })
    setGroupDialogVisible(true)
  }

  const openEditGroup = (group: EffectiveGroup) => {
    setGroupDialogMode('edit')
    setEditingGroup(group)
    setGroupForm({ code: group.code, name: group.name, parentGroupCode: group.parentGroupCode ?? '', sortOrder: group.sortOrder })
    setGroupDialogVisible(true)
  }

  const saveGroup = () => {
    if (groupDialogMode === 'create') {
      if (!groupForm.code.trim() || !groupForm.name.trim()) {
        notify.error('Mã và tên nhóm là bắt buộc')
        return
      }
      const result = createGroup(
        { code: groupForm.code.trim().toUpperCase(), name: groupForm.name.trim(), parentGroupCode: groupForm.parentGroupCode || null, sortOrder: groupForm.sortOrder, metadata: null },
        scope,
      )
      if (typeof result === 'string') {
        notify.error(result)
        return
      }
      notify.success(`Đã tạo nhóm "${result.name}"`)
    } else if (editingGroup) {
      const result = updateGroup(editingGroup.id, { name: groupForm.name.trim(), sortOrder: groupForm.sortOrder, metadata: null })
      if (typeof result === 'string') {
        notify.error(result)
        return
      }
      notify.success(`Đã cập nhật nhóm "${result.name}"`)
    }
    setGroupDialogVisible(false)
    refresh()
  }

  const askDeleteGroup = (group: EffectiveGroup) => {
    setConfirmDialog({
      open: true,
      title: 'Xoá nhóm',
      description: `Xoá nhóm "${group.name}" (${group.code})?`,
      variant: 'danger',
      confirmText: 'Xoá',
      onConfirm: () => {
        const result = deleteGroup(group.id)
        if (result !== true) {
          notify.error(result)
          setConfirmDialog(d => ({ ...d, open: false }))
          return
        }
        notify.success(`Đã xoá nhóm "${group.name}"`)
        if (selectedGroup?.code === group.code) setSelectedGroup(null)
        setConfirmDialog(d => ({ ...d, open: false }))
        refresh()
      },
    })
  }

  // ── Item actions ────────────────────────────────────────

  const openCreateItem = () => {
    if (!selectedGroup) return
    setItemDialogMode('create')
    setEditingItem(null)
    setItemForm({ code: '', name: '', parentInGroupItemId: '', sortOrder: effectiveItems.length + 1, isActive: true })
    setItemDialogVisible(true)
  }

  const openEditItem = (item: EffectiveItem) => {
    setItemDialogMode('edit')
    setEditingItem(item)
    setItemForm({ code: item.code, name: item.name, parentInGroupItemId: item.parentInGroupItemId ?? '', sortOrder: item.sortOrder, isActive: item.isActive })
    setItemDialogVisible(true)
  }

  const saveItem = () => {
    if (!selectedGroup) return
    if (itemDialogMode === 'create') {
      if (!itemForm.code.trim() || !itemForm.name.trim()) {
        notify.error('Mã và tên mục là bắt buộc')
        return
      }
      const result = createItem(
        {
          groupCode: selectedGroup.code,
          code: itemForm.code.trim().toUpperCase(),
          name: itemForm.name.trim(),
          parentItemId: null,
          parentInGroupItemId: itemForm.parentInGroupItemId || null,
          sortOrder: itemForm.sortOrder,
          metadata: null,
        },
        scope,
      )
      if (typeof result === 'string') {
        notify.error(result)
        return
      }
      notify.success(`Đã tạo mục "${result.name}"`)
    } else if (editingItem) {
      const result = updateItem(editingItem.id, {
        name: itemForm.name.trim(),
        parentInGroupItemId: itemForm.parentInGroupItemId || null,
        sortOrder: itemForm.sortOrder,
        isActive: itemForm.isActive,
        metadata: null,
      })
      if (typeof result === 'string') {
        notify.error(result)
        return
      }
      notify.success(`Đã cập nhật mục "${result.name}"`)
    }
    setItemDialogVisible(false)
    refresh()
  }

  const askDeleteItem = (item: EffectiveItem) => {
    setConfirmDialog({
      open: true,
      title: 'Xoá mục',
      description: `Xoá mục "${item.name}" (${item.code})?`,
      variant: 'danger',
      confirmText: 'Xoá',
      onConfirm: () => {
        const result = deleteItem(item.id)
        if (result !== true) {
          notify.error(result)
          setConfirmDialog(d => ({ ...d, open: false }))
          return
        }
        notify.success(`Đã xoá mục "${item.name}"`)
        setConfirmDialog(d => ({ ...d, open: false }))
        refresh()
      },
    })
  }

  // ── Override actions ────────────────────────────────────

  const openOverrideItem = (item: EffectiveItem) => {
    setOverridingItem(item)
    setOverrideForm({
      name: item.name,
      parentInGroupItemId: item.parentInGroupItemId ?? '',
      sortOrder: item.sortOrder,
      isActive: item.isActive,
      isHidden: false,
    })
    setOverrideDialogVisible(true)
  }

  const saveOverride = () => {
    if (!overridingItem || !selectedGroup) return
    const result = overrideItem(overridingItem.code, selectedGroup.code, scope, {
      name: overrideForm.name.trim(),
      parentInGroupItemId: overrideForm.parentInGroupItemId || null,
      sortOrder: overrideForm.sortOrder,
      isActive: overrideForm.isActive,
      isHidden: overrideForm.isHidden,
      metadata: overridingItem.metadata,
    })
    if (typeof result === 'string') {
      notify.error(result)
      return
    }
    notify.success(`Đã override mục "${overrideForm.name}"`)
    setOverrideDialogVisible(false)
    refresh()
  }

  const askHideItem = (item: EffectiveItem) => {
    if (!selectedGroup) return
    setConfirmDialog({
      open: true,
      title: 'Ẩn mục',
      description: `Ẩn mục "${item.name}" (${item.code}) khỏi danh sách? Mục sẽ không hiển thị cho scope ${scopeLabel(scope)}.`,
      variant: 'primary',
      confirmText: 'Ẩn',
      onConfirm: () => {
        const result = hideItem(item.code, selectedGroup.code, scope)
        if (result !== true) {
          notify.error(result)
          setConfirmDialog(d => ({ ...d, open: false }))
          return
        }
        notify.success(`Đã ẩn mục "${item.name}"`)
        setConfirmDialog(d => ({ ...d, open: false }))
        refresh()
      },
    })
  }

  const askRevertOverride = (item: EffectiveItem) => {
    if (!selectedGroup) return
    setConfirmDialog({
      open: true,
      title: 'Quay lại mặc định',
      description: `Quay lại mặc định cho mục "${item.name}" (${item.code})? Override sẽ bị xoá.`,
      variant: 'primary',
      confirmText: 'Quay lại MĐ',
      onConfirm: () => {
        const result = revertOverride(item.code, selectedGroup.code, scope)
        if (result !== true) {
          notify.error(result)
          setConfirmDialog(d => ({ ...d, open: false }))
          return
        }
        notify.success(`Đã quay lại mặc định cho "${item.name}"`)
        setConfirmDialog(d => ({ ...d, open: false }))
        refresh()
      },
    })
  }

  // ── Parent item options for dropdowns ───────────────────

  const parentItemOptions = useMemo(() => {
    return effectiveItems
      .filter(i => (itemDialogMode === 'edit' && editingItem ? i.id !== editingItem.id : true))
  }, [effectiveItems, itemDialogMode, editingItem])

  const overrideParentItemOptions = useMemo(() => {
    return effectiveItems
      .filter(i => overridingItem ? i.id !== overridingItem.id : true)
  }, [effectiveItems, overridingItem])

  const parentGroupOptions = useMemo(() => {
    return effectiveGroups
      .filter(g => !g.parentGroupCode && (groupDialogMode === 'edit' && editingGroup ? g.code !== editingGroup.code : true))
  }, [effectiveGroups, groupDialogMode, editingGroup])

  const canOverride = scope !== 'system'

  // ── Render ──────────────────────────────────────────────

  return (
    <div className="flex flex-col gap-4">
      <PageHeader
        title="Danh mục"
        description="Quản lý nhóm và mục danh mục dùng chung — System / Tenant / Org"
        actions={
          <div className="flex items-center gap-2">
            <label className="text-sm font-medium text-slate-600">Scope:</label>
            <select
              value={scope}
              onChange={e => { setScope(e.target.value as Scope); setSelectedGroup(null) }}
              className="h-9 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none focus:border-teal-600"
            >
              {SCOPE_OPTIONS.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
            </select>
            <Button
              unstyled
              className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 text-sm font-medium text-slate-700 shadow-sm transition-colors hover:bg-slate-50"
              onClick={() => setResetConfirmOpen(true)}
            >
              <RotateCcw className="h-3.5 w-3.5" />
              Đặt lại
            </Button>
          </div>
        }
      />

      <div className="flex gap-4" style={{ minHeight: 480 }}>
        {/* ── Left: Group list ── */}
        <div className="w-[380px] shrink-0 overflow-hidden rounded-lg border border-slate-200 bg-white">
          <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
            <h3 className="text-sm font-semibold text-slate-700">Nhóm danh mục</h3>
            <Button
              unstyled
              className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm transition-colors hover:bg-teal-700"
              onClick={openCreateGroup}
            >
              <Plus className="h-3.5 w-3.5" />
              Tạo nhóm
            </Button>
          </div>
          <div className="max-h-[440px] overflow-y-auto">
            {effectiveGroups.length === 0 ? (
              <div className="px-4 py-8 text-center text-sm text-slate-400">Chưa có nhóm danh mục</div>
            ) : (
              effectiveGroups.map(group => (
                <div
                  key={group.code}
                  className={`flex cursor-pointer items-center justify-between border-b border-slate-100 px-4 py-2.5 transition-colors hover:bg-slate-50 ${
                    selectedGroup?.code === group.code ? 'bg-teal-50 border-l-2 border-l-teal-500' : ''
                  }`}
                  onClick={() => setSelectedGroup(group)}
                >
                  <div className="min-w-0 flex-1">
                    <div className="flex items-center gap-2">
                      <span className="truncate text-sm font-medium text-slate-800">{group.name}</span>
                      <span className="shrink-0 text-xs text-slate-400">{group.code}</span>
                    </div>
                    <div className="mt-0.5 flex items-center gap-1">
                      {group.isSystem && <Tag value="System" severity="info" className="text-[10px]" />}
                      {group.isOverridden && <Tag value="Override" severity="warn" className="text-[10px]" />}
                      {group.parentGroupCode && <Tag value={`→ ${group.parentGroupCode}`} severity="secondary" className="text-[10px]" />}
                    </div>
                  </div>
                  <div className="flex shrink-0 gap-0.5">
                    <button
                      type="button"
                      className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700"
                      title="Sửa nhóm"
                      onClick={e => { e.stopPropagation(); openEditGroup(group) }}
                    >
                      <Pencil className="h-3.5 w-3.5" />
                    </button>
                    {!group.isSystem && (
                      <button
                        type="button"
                        className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600"
                        title="Xoá nhóm"
                        onClick={e => { e.stopPropagation(); askDeleteGroup(group) }}
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    )}
                  </div>
                </div>
              ))
            )}
          </div>
        </div>

        {/* ── Right: Item tree ── */}
        <div className="flex-1 overflow-hidden rounded-lg border border-slate-200 bg-white">
          <div className="flex items-center justify-between border-b border-slate-200 px-4 py-3">
            <h3 className="text-sm font-semibold text-slate-700">
              {selectedGroup ? `Mục — ${selectedGroup.name} (${selectedGroup.code})` : 'Chọn nhóm để xem mục'}
            </h3>
            {selectedGroup && (
              <Button
                unstyled
                className="inline-flex h-8 items-center gap-1.5 rounded-lg bg-teal-600 px-3 text-xs font-semibold text-white shadow-sm transition-colors hover:bg-teal-700"
                onClick={openCreateItem}
              >
                <Plus className="h-3.5 w-3.5" />
                Tạo mục
              </Button>
            )}
          </div>
          {selectedGroup ? (
            <div className="max-h-[440px] overflow-y-auto">
              {treeNodes.length === 0 ? (
                <div className="px-4 py-8 text-center text-sm text-slate-400">Chưa có mục trong nhóm này</div>
              ) : (
                <table className="w-full text-sm">
                  <thead className="sticky top-0 z-10 bg-slate-50 text-left">
                    <tr className="border-b border-slate-200">
                      <th className="px-4 py-2 font-medium text-slate-600" style={{ minWidth: 200 }}>Tên mục</th>
                      <th className="px-2 py-2 font-medium text-slate-600" style={{ width: 90 }}>Mã</th>
                      <th className="px-2 py-2 font-medium text-slate-600" style={{ width: 70 }}>Scope</th>
                      <th className="px-2 py-2 font-medium text-slate-600" style={{ width: 150 }}>Trạng thái</th>
                      {extensionConfig && <th className="px-2 py-2 font-medium text-slate-600" style={{ width: 80 }}>Mở rộng</th>}
                      <th className="px-2 py-2 font-medium text-slate-600 text-right" style={{ width: 40 }}>TT</th>
                      <th className="px-2 py-2 font-medium text-slate-600" style={{ width: 170 }}>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {treeNodes.map(node => (
                      <ItemTreeRows
                        key={node.key}
                        node={node}
                        depth={0}
                        scope={scope}
                        canOverride={canOverride}
                        onEdit={openEditItem}
                        onDelete={askDeleteItem}
                        onOverride={openOverrideItem}
                        onHide={askHideItem}
                        onRevert={askRevertOverride}
                        hasExtension={!!extensionConfig}
                        extensionMap={extensionMap}
                        onExtension={(item) => {
                          setExtItem(item)
                          const ext = getExtension(item.id)
                          setExtForm({ icon: ext?.icon ?? 'circle', color: ext?.color ?? '#64748b' })
                          setExtDialogVisible(true)
                        }}
                      />
                    ))}
                  </tbody>
                </table>
              )}
            </div>
          ) : (
            <div className="flex h-[440px] items-center justify-center text-sm text-slate-400">
              Chọn một nhóm danh mục ở bên trái để xem mục
            </div>
          )}
        </div>
      </div>

      {/* ── Dialog: Create/Edit Group ── */}
      <FeatureDialog
        open={groupDialogVisible}
        onClose={() => setGroupDialogVisible(false)}
        title={groupDialogMode === 'create' ? 'Tạo nhóm danh mục' : `Sửa nhóm — ${editingGroup?.code}`}
        description={`Scope: ${scopeLabel(scope)}`}
        onSubmit={e => { e.preventDefault(); saveGroup() }}
        submitLabel={groupDialogMode === 'create' ? 'Tạo' : 'Lưu'}
        size="md"
      >
        <div className="flex flex-col gap-4">
          <div>
            <label className={labelClass}>Mã nhóm</label>
            <input
              type="text"
              value={groupForm.code}
              onChange={e => setGroupForm(f => ({ ...f, code: e.target.value }))}
              disabled={groupDialogMode === 'edit'}
              placeholder="VD: JOB_TITLE"
              className={`${inputClass} uppercase`}
            />
          </div>
          <div>
            <label className={labelClass}>Tên nhóm</label>
            <input
              type="text"
              value={groupForm.name}
              onChange={e => setGroupForm(f => ({ ...f, name: e.target.value }))}
              placeholder="VD: Chức danh"
              className={inputClass}
            />
          </div>
          <div>
            <label className={labelClass}>Nhóm cha (inter-group, 1 cấp)</label>
            <select
              value={groupForm.parentGroupCode}
              onChange={e => setGroupForm(f => ({ ...f, parentGroupCode: e.target.value }))}
              disabled={groupDialogMode === 'edit'}
              className={selectClass}
            >
              <option value="">(Không có)</option>
              {parentGroupOptions.map(g => (
                <option key={g.code} value={g.code}>{g.name} ({g.code})</option>
              ))}
            </select>
          </div>
          <div>
            <label className={labelClass}>Thứ tự</label>
            <input
              type="number"
              value={groupForm.sortOrder}
              onChange={e => setGroupForm(f => ({ ...f, sortOrder: Number(e.target.value) || 0 }))}
              min={0}
              className={inputClass}
            />
          </div>
        </div>
      </FeatureDialog>

      {/* ── Dialog: Create/Edit Item ── */}
      <FeatureDialog
        open={itemDialogVisible}
        onClose={() => setItemDialogVisible(false)}
        title={itemDialogMode === 'create' ? `Tạo mục — ${selectedGroup?.name}` : `Sửa mục — ${editingItem?.code}`}
        description={`Scope: ${scopeLabel(scope)} · Nhóm: ${selectedGroup?.code ?? ''}`}
        onSubmit={e => { e.preventDefault(); saveItem() }}
        submitLabel={itemDialogMode === 'create' ? 'Tạo' : 'Lưu'}
        size="md"
      >
        <div className="flex flex-col gap-4">
          <div>
            <label className={labelClass}>Mã mục</label>
            <input
              type="text"
              value={itemForm.code}
              onChange={e => setItemForm(f => ({ ...f, code: e.target.value }))}
              disabled={itemDialogMode === 'edit'}
              placeholder="VD: KS"
              className={`${inputClass} uppercase`}
            />
          </div>
          <div>
            <label className={labelClass}>Tên mục</label>
            <input
              type="text"
              value={itemForm.name}
              onChange={e => setItemForm(f => ({ ...f, name: e.target.value }))}
              placeholder="VD: Kỹ sư"
              className={inputClass}
            />
          </div>
          <div>
            <label className={labelClass}>Mục cha (intra-group)</label>
            <select
              value={itemForm.parentInGroupItemId}
              onChange={e => setItemForm(f => ({ ...f, parentInGroupItemId: e.target.value }))}
              className={selectClass}
            >
              <option value="">(Không có)</option>
              {parentItemOptions.map(i => (
                <option key={i.id} value={i.id}>{i.name} ({i.code})</option>
              ))}
            </select>
          </div>
          <div>
            <label className={labelClass}>Thứ tự</label>
            <input
              type="number"
              value={itemForm.sortOrder}
              onChange={e => setItemForm(f => ({ ...f, sortOrder: Number(e.target.value) || 0 }))}
              min={0}
              className={inputClass}
            />
          </div>
          {itemDialogMode === 'edit' && (
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                checked={itemForm.isActive}
                onChange={e => setItemForm(f => ({ ...f, isActive: e.target.checked }))}
                className={checkboxClass}
              />
              Hoạt động
            </label>
          )}
        </div>
      </FeatureDialog>

      {/* ── Dialog: Override Item ── */}
      <FeatureDialog
        open={overrideDialogVisible}
        onClose={() => setOverrideDialogVisible(false)}
        title={`Tuỳ chỉnh mục — ${overridingItem?.code}`}
        description={`Override từ ${scopeLabel(overridingItem?.scope ?? 'system')} cho ${scopeLabel(scope)}`}
        onSubmit={e => { e.preventDefault(); saveOverride() }}
        submitLabel="Lưu override"
        size="md"
      >
        {overridingItem && (
          <div className="flex flex-col gap-4">
            <div className="rounded-lg bg-amber-50 p-3 text-xs text-amber-700">
              Đang tuỳ chỉnh mục <strong>{overridingItem.code}</strong> từ scope <strong>{scopeLabel(overridingItem.scope)}</strong> cho scope <strong>{scopeLabel(scope)}</strong>.
              Module tiêu thụ vẫn nhận Id bản gốc — không ảnh hưởng tham chiếu.
            </div>
            <div>
              <label className={labelClass}>Tên hiển thị</label>
              <input
                type="text"
                value={overrideForm.name}
                onChange={e => setOverrideForm(f => ({ ...f, name: e.target.value }))}
                placeholder="Tên mới cho scope này"
                className={inputClass}
              />
            </div>
            <div>
              <label className={labelClass}>Mục cha (intra-group)</label>
              <select
                value={overrideForm.parentInGroupItemId}
                onChange={e => setOverrideForm(f => ({ ...f, parentInGroupItemId: e.target.value }))}
                className={selectClass}
              >
                <option value="">(Không có)</option>
                {overrideParentItemOptions.map(i => (
                  <option key={i.id} value={i.id}>{i.name} ({i.code})</option>
                ))}
              </select>
            </div>
            <div>
              <label className={labelClass}>Thứ tự</label>
              <input
                type="number"
                value={overrideForm.sortOrder}
                onChange={e => setOverrideForm(f => ({ ...f, sortOrder: Number(e.target.value) || 0 }))}
                min={0}
                className={inputClass}
              />
            </div>
            <div className="flex items-center gap-6">
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={overrideForm.isActive}
                  onChange={e => setOverrideForm(f => ({ ...f, isActive: e.target.checked }))}
                  className={checkboxClass}
                />
                Hoạt động
              </label>
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={overrideForm.isHidden}
                  onChange={e => setOverrideForm(f => ({ ...f, isHidden: e.target.checked }))}
                  className={checkboxClass}
                />
                Ẩn
              </label>
            </div>
          </div>
        )}
      </FeatureDialog>

      {/* ── Confirm dialogs ── */}
      <ConfirmDialog
        open={confirmDialog.open}
        onClose={() => setConfirmDialog(d => ({ ...d, open: false }))}
        onConfirm={confirmDialog.onConfirm}
        title={confirmDialog.title}
        description={confirmDialog.description}
        variant={confirmDialog.variant}
        confirmText={confirmDialog.confirmText}
      />
      <ConfirmDialog
        open={resetConfirmOpen}
        onClose={() => setResetConfirmOpen(false)}
        onConfirm={() => {
          resetStore()
          setSelectedGroup(null)
          refresh()
          setResetConfirmOpen(false)
          notify.info('Dữ liệu danh mục đã trở về trạng thái seed')
        }}
        title="Đặt lại dữ liệu"
        description="Đặt lại toàn bộ dữ liệu danh mục về trạng thái ban đầu?"
        variant="danger"
        confirmText="Đặt lại"
      />

      {/* ── Dialog: Extension (satellite — D5, CAT-BR-031) ── */}
      <FeatureDialog
        open={extDialogVisible}
        onClose={() => setExtDialogVisible(false)}
        title={`Mở rộng — ${extItem?.name ?? ''}`}
        description={`${extensionConfig?.label ?? 'Extension'} · Satellite data (module consumer sở hữu)`}
        onSubmit={e => {
          e.preventDefault()
          if (!extItem) return
          setExtension(extItem.id, { icon: extForm.icon, color: extForm.color })
          refresh()
          setExtDialogVisible(false)
          notify.success(`Đã lưu mở rộng cho "${extItem.name}"`)
        }}
        submitLabel="Lưu"
      >
        <div className="flex flex-col gap-4">
          {/* Icon selector */}
          <div>
            <label className={labelClass}>Biểu tượng (Icon)</label>
            <div className="flex flex-wrap gap-1.5">
              {ALLOWED_ICONS.map(icon => (
                <button
                  key={icon}
                  type="button"
                  className={`inline-flex h-9 items-center gap-1.5 rounded-lg border px-2.5 text-xs transition ${extForm.icon === icon ? 'border-teal-600 bg-teal-50 text-teal-700 font-medium' : 'border-slate-200 bg-white text-slate-600 hover:border-slate-300'}`}
                  onClick={() => setExtForm(f => ({ ...f, icon }))}
                >
                  {icon}
                </button>
              ))}
            </div>
          </div>
          {/* Color picker */}
          <div>
            <label className={labelClass}>Màu (Color)</label>
            <div className="flex flex-wrap gap-2">
              {ALLOWED_COLORS.map(color => (
                <button
                  key={color}
                  type="button"
                  className={`inline-flex h-8 w-8 items-center justify-center rounded-full border-2 transition ${extForm.color === color ? 'border-slate-800 ring-2 ring-offset-1 ring-slate-300' : 'border-transparent hover:border-slate-300'}`}
                  style={{ backgroundColor: color }}
                  onClick={() => setExtForm(f => ({ ...f, color }))}
                  title={color}
                />
              ))}
            </div>
          </div>
          {/* Preview */}
          <div className="rounded-lg border border-slate-200 bg-slate-50 p-3">
            <span className="text-xs text-slate-500 mb-1 block">Xem trước</span>
            <span className="inline-flex items-center gap-2">
              <span className="inline-flex h-8 w-8 items-center justify-center rounded-lg text-xs font-medium text-white" style={{ backgroundColor: extForm.color }}>
                {extForm.icon.slice(0, 3)}
              </span>
              <span className="text-sm font-medium text-slate-700">{extItem?.name}</span>
              <span className="inline-block h-4 w-4 rounded-full" style={{ backgroundColor: extForm.color }} />
              <span className="text-xs text-slate-400">{extForm.icon} · {extForm.color}</span>
            </span>
          </div>
        </div>
      </FeatureDialog>
    </div>
  )
}

// ─── Tree row component ─────────────────────────────────────

type ItemTreeRowsProps = {
  node: CatalogTreeNode
  depth: number
  scope: Scope
  canOverride: boolean
  hasExtension: boolean
  extensionMap: Map<string, CatalogItemExtension>
  onEdit: (item: EffectiveItem) => void
  onDelete: (item: EffectiveItem) => void
  onOverride: (item: EffectiveItem) => void
  onHide: (item: EffectiveItem) => void
  onRevert: (item: EffectiveItem) => void
  onExtension: (item: EffectiveItem) => void
}

function ItemTreeRows({ node, depth, scope, canOverride, hasExtension, extensionMap, onEdit, onDelete, onOverride, onHide, onRevert, onExtension }: ItemTreeRowsProps) {
  const [expanded, setExpanded] = useState(true)
  const item = node.data
  const hasChildren = node.children.length > 0

  const isFromHigherScope = (scope === 'org' && item.scope !== 'org') || (scope === 'tenant' && item.scope === 'system')

  const scopeColor = item.scope === 'system' ? 'info' : item.scope === 'tenant' ? 'secondary' : 'success'

  return (
    <>
      <tr className="border-b border-slate-100 transition-colors hover:bg-slate-50">
        {/* Name with tree indent */}
        <td className="px-4 py-2">
          <div className="flex items-center" style={{ paddingLeft: depth * 24 }}>
            {hasChildren ? (
              <button
                type="button"
                className="mr-1 inline-flex h-5 w-5 shrink-0 items-center justify-center rounded text-slate-400 hover:bg-slate-200 hover:text-slate-700"
                onClick={() => setExpanded(e => !e)}
              >
                {expanded ? <ChevronDown className="h-3.5 w-3.5" /> : <ChevronRight className="h-3.5 w-3.5" />}
              </button>
            ) : (
              <span className="mr-1 inline-block w-5" />
            )}
            <span className={!item.isActive ? 'text-slate-400 line-through' : 'text-slate-800'}>{item.name}</span>
          </div>
        </td>
        {/* Code */}
        <td className="px-2 py-2 text-xs text-slate-500">{item.code}</td>
        {/* Scope */}
        <td className="px-2 py-2">
          <Tag value={scopeLabel(item.scope)} severity={scopeColor} className="text-[10px]" />
        </td>
        {/* Badges */}
        <td className="px-2 py-2">
          <span className="flex flex-wrap gap-1">
            {item.isSystem && <Tag value="System" severity="info" className="text-[10px]" />}
            {item.isOverridden && <Tag value="Override" severity="warn" className="text-[10px]" />}
            {!item.isActive && <Tag value="Vô hiệu" severity="danger" className="text-[10px]" />}
          </span>
        </td>
        {/* Extension (satellite — icon, color) */}
        {hasExtension && (
          <td className="px-2 py-2">
            {(() => {
              const ext = extensionMap.get(item.id)
              if (!ext) return <span className="text-xs text-slate-300">—</span>
              return (
                <span className="flex items-center gap-1.5">
                  <span className="inline-flex h-5 w-5 items-center justify-center rounded" style={{ backgroundColor: ext.color + '22', color: ext.color }}>
                    <span className="text-[10px]">{ext.icon.slice(0, 2)}</span>
                  </span>
                  <span className="inline-block h-3.5 w-3.5 rounded-full border border-slate-200" style={{ backgroundColor: ext.color }} title={ext.color} />
                </span>
              )
            })()}
          </td>
        )}
        {/* Sort order */}
        <td className="px-2 py-2 text-right text-xs text-slate-500">{item.sortOrder}</td>
        {/* Actions */}
        <td className="px-2 py-2">
          <span className="flex gap-0.5">
            {!isFromHigherScope && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700" title="Sửa" onClick={() => onEdit(item)}>
                <Pencil className="h-3.5 w-3.5" />
              </button>
            )}
            {hasExtension && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-purple-500 hover:bg-purple-50 hover:text-purple-700" title="Mở rộng (icon, màu)" onClick={() => onExtension(item)}>
                <Palette className="h-3.5 w-3.5" />
              </button>
            )}
            {isFromHigherScope && canOverride && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-amber-500 hover:bg-amber-50 hover:text-amber-700" title="Tuỳ chỉnh (override)" onClick={() => onOverride(item)}>
                <Copy className="h-3.5 w-3.5" />
              </button>
            )}
            {isFromHigherScope && canOverride && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-700" title="Ẩn" onClick={() => onHide(item)}>
                <EyeOff className="h-3.5 w-3.5" />
              </button>
            )}
            {item.isOverridden && canOverride && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-blue-500 hover:bg-blue-50 hover:text-blue-700" title="Quay lại mặc định" onClick={() => onRevert(item)}>
                <Undo2 className="h-3.5 w-3.5" />
              </button>
            )}
            {!isFromHigherScope && !item.isSystem && (
              <button type="button" className="inline-flex h-7 w-7 items-center justify-center rounded text-slate-400 hover:bg-red-50 hover:text-red-600" title="Xoá" onClick={() => onDelete(item)}>
                <Trash2 className="h-3.5 w-3.5" />
              </button>
            )}
          </span>
        </td>
      </tr>
      {expanded && node.children.map(child => (
        <ItemTreeRows
          key={child.key}
          node={child}
          depth={depth + 1}
          scope={scope}
          canOverride={canOverride}
          hasExtension={hasExtension}
          extensionMap={extensionMap}
          onEdit={onEdit}
          onDelete={onDelete}
          onOverride={onOverride}
          onHide={onHide}
          onRevert={onRevert}
          onExtension={onExtension}
        />
      ))}
    </>
  )
}
