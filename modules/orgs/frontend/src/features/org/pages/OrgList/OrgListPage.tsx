import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type FormEventHandler,
  type ReactNode,
} from 'react'
import { Eye, Lock, Pencil, Plus } from 'lucide-react'
import {
  AdminList,
  Button,
  ConfirmDialog,
  FeatureDialog,
  ListPagination,
  getErrorMessage,
  handleAction,
  notify,
  useListPagination,
  type ActionProps,
  type AdminListColumn,
  type RowActionItem,
} from '@platform/core'
import {
  OrgDetailView,
  OrgForm,
  OrgLockBadge,
  OrgPageShell,
  OrgTable,
} from '../../components'
import { btnPrimaryClass, fieldInputClass } from '../../components/fieldStyles'
import { useOrgForm } from '../../hooks'
import { getOrgMessages, type OrgLocale } from '../../localization'
import { ORG_PERMISSIONS, hasOrgPermission } from '../../permission'
import {
  callCreateOrg,
  callCreateOrgApp,
  callGetOrg,
  callListOrgTenantCatalog,
  callListOrgs,
  callSetOrgLock,
  callSetOrgLockApp,
  callUpdateOrg,
  callUpdateOrgApp,
  configureOrgRequestScope,
  type OrgTenantOption,
} from '../../services'
import {
  ORG_LOCK_LEVEL,
  ORG_LOCK_LEVEL_OPTIONS,
  type CreateOrgAppPayload,
  type CreateOrgPayload,
  type Org,
  type OrgApiSurface,
  type OrgLockLevelValue,
  type UpdateOrgPayload,
} from '../../types'
import { resolveOrgContent, unwrapOrgBody, type OrgSlotContent } from '../../utils'
import {
  orgFormDefaultValues,
  toOrgFormValues,
  type OrgFormData,
} from '../../validation'

/* Bộ đếm request chỉ đọc trong callback async (reload / getById), không trong render. */
/* eslint-disable react-hooks/refs */

type FormDialogMode = 'create' | 'edit' | 'view' | null
type LockFilter = OrgLockLevelValue | 'all'

const LOCK_LEVEL_VALUES = ORG_LOCK_LEVEL_OPTIONS.map((o) => o.value)

/** Yêu cầu đổi mức khoá đang chờ xác nhận */
export type OrgPendingLock = {
  org: Org
  level: OrgLockLevelValue
}

export type OrgListQuery = {
  search: string
  lockLevel?: OrgLockLevelValue
  /** Chỉ Platform: lọc org của một tenant */
  tenantId?: string
  page: number
  size: number
}

export type OrgListPageContentContext = {
  items: Org[]
  total: number
  loading: boolean
  /** Vùng API page đang dùng — `platform` khi `platformCatalog`, ngược lại `app` (chỉ đọc). */
  surface: OrgApiSurface
  searchInput: string
  setSearchInput: (value: string) => void
  lockFilter: LockFilter
  setLockFilter: (value: LockFilter) => void
  reload: () => Promise<void>
  openCreate: () => void
  openEdit: (org: Org) => void
  openView: (org: Org) => void
  requestLockChange: (org: Org, level: OrgLockLevelValue) => void
  pendingLock: OrgPendingLock | null
  changingLock: boolean
  cancelLockChange: () => void
  confirmLockChange: () => void | Promise<void>
  page: number
  size: number
  totalPages: number
  DefaultToolbar: ReactNode
  DefaultTable: ReactNode
  DefaultPagination: ReactNode
  DefaultDialogs: ReactNode
  DefaultContent: ReactNode
}

export type OrgListPageProps = {
  items?: Org[]
  loading?: boolean
  total?: number
  locale?: OrgLocale
  title?: string
  description?: string
  className?: string
  headerActions?: ReactNode
  /**
   * Ẩn tạo / sửa / đổi mức khoá khi host không có quyền quản lý.
   * Chỉ có tác dụng khi `platformCatalog` — App không ghi org (ADR realm-scope-lock D3).
   */
  canManage?: boolean
  /**
   * Mã quyền của người dùng (từ `/api/v1/me`). Có truyền thì ẩn nút theo `Platform.Org.Create|Update|Delete`;
   * không truyền = theo `canManage`. `*` / `System.All` = mọi quyền. `canManage=false` vẫn ẩn hết.
   */
  grants?: readonly string[]
  /**
   * `true` = shell Platform: gọi `/platform/orgs` (catalog đa-tenant, form có chọn tenant chủ).
   * `false` = shell App: gọi `/app/orgs`, chỉ đọc.
   */
  platformCatalog?: boolean
  /** Chỉ App: tenant làm việc gửi lên header `X-Tenant-Id` khi host không gắn sẵn. */
  tenantId?: string
  /** Chỉ App: organization làm việc gửi lên header `X-Org-Id` khi host không gắn sẵn. */
  orgId?: string
  /**
   * Host giữ tham chiếu ổn định. Chỉ gọi khi page ở chế độ controlled (`items` được truyền).
   */
  onQueryChange?: (query: OrgListQuery) => void
  callback?: {
    /** Chỉ dùng khi `platformCatalog` — payload có `tenantId`. App dùng `createApp`. */
    create?: ActionProps<{ data: OrgFormData }, CreateOrgPayload, Org>
    /** Chỉ dùng khi không `platformCatalog` (App) — payload không có `tenantId` (ambient từ JWT). */
    createApp?: ActionProps<{ data: OrgFormData }, CreateOrgAppPayload, Org>
    update?: ActionProps<
      { org: Org; data: OrgFormData },
      { id: string; data: UpdateOrgPayload },
      Org
    >
    /** Đổi mức khoá — mặc định `PATCH v1/{platform|app}/orgs/{id}/lock` body `{ level }` */
    setLock?: ActionProps<
      { org: Org; level: OrgLockLevelValue },
      { id: string; level: OrgLockLevelValue },
      Org
    >
  }
  content?: OrgSlotContent<OrgListPageContentContext>
  withShell?: boolean
  withDialogs?: boolean
}

export function OrgListPage({
  items: itemsProp,
  loading: loadingProp,
  total: totalProp,
  locale = 'vi',
  title,
  description,
  className,
  headerActions,
  canManage = true,
  grants,
  platformCatalog = false,
  tenantId,
  orgId,
  onQueryChange,
  callback,
  content,
  withShell = true,
  withDialogs = true,
}: OrgListPageProps) {
  const messages = getOrgMessages(locale)
  const controlled = itemsProp != null
  const surface: OrgApiSurface = platformCatalog ? 'platform' : 'app'
  // ORG-AC-026..034: App mode cho phép ghi khi host truyền canManage=true (quản trị tenant tự quản lý Org).
  const canWrite = canManage
  // Không truyền grants = theo canWrite như cũ để host khác không gãy.
  const canCreate = canWrite && (!grants || hasOrgPermission(grants, ORG_PERMISSIONS.create))
  const canUpdate = canWrite && (!grants || hasOrgPermission(grants, ORG_PERMISSIONS.update))
  const canLock = canWrite && (!grants || hasOrgPermission(grants, ORG_PERMISSIONS.lock))
  const requestSeq = useRef(0)
  const detailSeq = useRef(0)

  const [internalItems, setInternalItems] = useState<Org[]>([])
  const [internalLoading, setInternalLoading] = useState(!controlled)
  const [searchInput, setSearchInput] = useState('')
  const [search, setSearch] = useState('')
  const [lockFilter, setLockFilter] = useState<LockFilter>('all')
  const [formMode, setFormMode] = useState<FormDialogMode>(null)
  const [editingOrg, setEditingOrg] = useState<Org | null>(null)
  const [pendingLock, setPendingLock] = useState<OrgPendingLock | null>(null)
  const [changingLock, setChangingLock] = useState(false)
  const [catalogTenants, setCatalogTenants] = useState<OrgTenantOption[]>([])
  const [tenantFilterId, setTenantFilterId] = useState('')

  const {
    register,
    control,
    watch,
    setValue,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useOrgForm({ platformCatalog })
  const [parentOptions, setParentOptions] = useState<Org[]>([])
  const parentSeq = useRef(0)
  const formTenantId = watch('tenantId')

  const items = controlled ? itemsProp : internalItems
  const lockLevel = lockFilter === 'all' ? undefined : lockFilter
  const tenantFilter = platformCatalog && tenantFilterId ? tenantFilterId : undefined
  const total = controlled ? (totalProp ?? items.length) : items.length
  const loading = controlled ? Boolean(loadingProp) : internalLoading

  const {
    page,
    size,
    pageInput,
    totalPages,
    setPage,
    setSize,
    setPageInput,
    commitPageInput,
    resetPage,
  } = useListPagination({ total })

  useEffect(() => {
    if (platformCatalog) return
    configureOrgRequestScope({ tenantId, orgId })
  }, [platformCatalog, tenantId, orgId])

  useEffect(() => {
    if (!platformCatalog) return
    let cancelled = false
    void (async () => {
      try {
        const rows = await callListOrgTenantCatalog()
        if (!cancelled) setCatalogTenants(rows)
      } catch (error) {
        if (!cancelled) {
          setCatalogTenants([])
          notify.error(getErrorMessage(error, messages.form.loadError))
        }
      }
    })()
    return () => {
      cancelled = true
    }
  }, [platformCatalog, messages.form.loadError])

  // Org cha cùng tenant đã chọn (DEC-ARC-009) — nạp theo tenant của form (Platform) hoặc danh sách ambient (App).
  useEffect(() => {
    if (formMode !== 'create') {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setParentOptions([])
      return
    }
    // Platform: cần chọn tenant trước; App: tenant ambient sẵn có.
    if (platformCatalog && !formTenantId) {
      // eslint-disable-next-line react-hooks/set-state-in-effect
      setParentOptions([])
      return
    }
    const seq = parentSeq.current + 1
    parentSeq.current = seq
    // Đổi tenant thì org cha đã chọn không còn thuộc tenant mới — xoá để POST không gửi parentId lạ (98307).
    setValue('parentId', '')
    void (async () => {
      try {
        const response = platformCatalog
          ? await callListOrgs('platform', { tenantId: formTenantId })
          : await callListOrgs('app')
        if (seq !== parentSeq.current) return
        const list = unwrapOrgBody<Org[]>(response.data, messages.form.loadError)
        setParentOptions(Array.isArray(list) ? list : [])
      } catch (error) {
        if (seq !== parentSeq.current) return
        setParentOptions([])
        notify.error(getErrorMessage(error, messages.form.loadError))
      }
    })()
  }, [formMode, platformCatalog, formTenantId, messages.form.loadError])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      if (searchInput === search) return
      setSearch(searchInput)
      resetPage()
    }, 350)
    return () => window.clearTimeout(timer)
  }, [searchInput, search, resetPage])

  const reload = useCallback(async () => {
    if (controlled) return
    const seq = requestSeq.current + 1
    requestSeq.current = seq
    setInternalLoading(true)
    try {
      const response = await callListOrgs(surface, {
        search,
        lockLevel,
        tenantId: tenantFilter,
      })
      if (seq !== requestSeq.current) return
      const list = unwrapOrgBody<Org[]>(response.data, messages.form.loadError)
      setInternalItems(Array.isArray(list) ? list : [])
    } catch (error) {
      if (seq !== requestSeq.current) return
      setInternalItems([])
      notify.error(getErrorMessage(error, messages.form.loadError))
    } finally {
      if (seq === requestSeq.current) setInternalLoading(false)
    }
  }, [controlled, surface, search, lockLevel, tenantFilter, messages.form.loadError])

  useEffect(() => {
    // Tải lại khi bộ lọc đổi. setState nằm trong reload — đúng hợp đồng danh sách.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void reload()
  }, [reload])

  useEffect(() => {
    if (!controlled || !onQueryChange) return
    onQueryChange({ search, lockLevel, tenantId: tenantFilter, page, size })
  }, [controlled, onQueryChange, search, lockLevel, tenantFilter, page, size])

  const pageItems = useMemo(() => {
    if (controlled) return items
    const start = (page - 1) * size
    return items.slice(start, start + size)
  }, [controlled, items, page, size])

  const closeFormDialog = () => {
    detailSeq.current += 1
    setFormMode(null)
    setEditingOrg(null)
  }

  const openCreate = () => {
    // Huỷ response "Sửa" đang bay để không đè form Tạo đang gõ.
    detailSeq.current += 1
    setEditingOrg(null)
    setFormMode('create')
    reset(orgFormDefaultValues)
  }

  const openLoaded = async (org: Org, mode: 'edit' | 'view') => {
    const seq = detailSeq.current + 1
    detailSeq.current = seq
    try {
      const response = await callGetOrg(surface, org.id)
      if (seq !== detailSeq.current) return
      const fresh = unwrapOrgBody<Org>(response.data, messages.form.loadError)
      setEditingOrg(fresh)
      setFormMode(mode)
      if (mode === 'edit') reset(toOrgFormValues(fresh))
    } catch (error) {
      if (seq !== detailSeq.current) return
      notify.error(getErrorMessage(error, messages.form.loadError))
    }
  }

  const onSaveForm: FormEventHandler<HTMLFormElement> = handleSubmit(
    async (data) => {
      try {
        if (formMode === 'create') {
          if (surface === 'platform') {
            // Platform: tenant chủ phải chọn tường minh (ADR realm-scope-lock D3).
            const ownerTenantId = data.tenantId?.trim()
            if (!ownerTenantId) {
              notify.error(messages.form.tenantRequired)
              return
            }
            const outcome = await handleAction({
              ctx: { data },
              callback: callback?.create,
              defaultSubmit: async (payload) => {
                const response = await callCreateOrg(payload)
                return unwrapOrgBody<Org>(response.data, messages.form.saveError)
              },
              getPayload: ({ data: form }) => ({
                code: form.code,
                name: form.name,
                tenantId: ownerTenantId,
                parentId: form.parentId?.trim() || null,
                initialAdmin: {
                  username: form.initialAdmin.username?.trim() ?? '',
                  email: form.initialAdmin.email?.trim() ?? '',
                  password: form.initialAdmin.password?.trim() ?? '',
                  displayName: form.initialAdmin.displayName?.trim() || null,
                },
              }),
              onSuccess: async () => {
                closeFormDialog()
                await reload()
              },
            })
            if (outcome.status === 'cancelled') return
            notify.success(messages.form.saveSuccess)
          } else {
            // App (ORG-AC-026): tenant ambient từ JWT, không gửi tenantId.
            const outcome = await handleAction<
              { data: OrgFormData },
              CreateOrgAppPayload,
              Org
            >({
              ctx: { data },
              callback: callback?.createApp,
              defaultSubmit: async (payload) => {
                const response = await callCreateOrgApp(payload)
                return unwrapOrgBody<Org>(response.data, messages.form.saveError)
              },
              getPayload: ({ data: form }) => ({
                code: form.code,
                name: form.name,
                parentId: form.parentId?.trim() || null,
                initialAdmin: {
                  username: form.initialAdmin.username?.trim() ?? '',
                  email: form.initialAdmin.email?.trim() ?? '',
                  password: form.initialAdmin.password?.trim() ?? '',
                  displayName: form.initialAdmin.displayName?.trim() || null,
                },
              }),
              onSuccess: async () => {
                closeFormDialog()
                await reload()
              },
            })
            if (outcome.status === 'cancelled') return
            notify.success(messages.form.saveSuccess)
          }
          return
        }

        if (formMode === 'edit' && editingOrg) {
          const submitUpdate = surface === 'platform' ? callUpdateOrg : callUpdateOrgApp
          const outcome = await handleAction({
            ctx: { org: editingOrg, data },
            callback: callback?.update,
            defaultSubmit: async (request) => {
              const response = await submitUpdate(request.id, request.data)
              return unwrapOrgBody<Org>(response.data, messages.form.saveError)
            },
            getPayload: ({ org, data: form }) => ({
              id: org.id,
              data: { code: form.code, name: form.name },
            }),
            onSuccess: async () => {
              closeFormDialog()
              await reload()
            },
          })
          if (outcome.status === 'cancelled') return
          notify.success(messages.form.saveSuccess)
        }
      } catch (error) {
        notify.error(getErrorMessage(error, messages.form.saveError))
      }
    },
  )

  const confirmLockChange = async () => {
    if (!pendingLock) return
    setChangingLock(true)
    const submitLock = surface === 'platform' ? callSetOrgLock : callSetOrgLockApp
    try {
      const outcome = await handleAction({
        ctx: { org: pendingLock.org, level: pendingLock.level },
        callback: callback?.setLock,
        defaultSubmit: async (request) => {
          const response = await submitLock(request.id, request.level)
          return unwrapOrgBody<Org>(response.data, messages.form.saveError)
        },
        getPayload: ({ org, level }) => ({ id: org.id, level }),
        onSuccess: async () => {
          setPendingLock(null)
          await reload()
        },
      })
      if (outcome.status === 'cancelled') return
      notify.success(messages.lock.success)
    } catch (error) {
      notify.error(getErrorMessage(error, messages.form.saveError))
    } finally {
      setChangingLock(false)
    }
  }

  const requestLockChange = (org: Org, level: OrgLockLevelValue) =>
    setPendingLock({ org, level })

  const changeLockFilter = (value: LockFilter) => {
    setLockFilter(value)
    resetPage()
  }

  const tenantNameById = useMemo(() => {
    const map = new Map<string, string>()
    for (const tenant of catalogTenants) {
      map.set(tenant.id, `${tenant.code} — ${tenant.name}`)
    }
    return map
  }, [catalogTenants])

  // Tên org cha tra từ danh sách đang có; org cha ngoài trang / ngoài bộ lọc thì bảng hiện id rút gọn.
  const parentNameById = useMemo(() => {
    const map = new Map<string, string>()
    for (const org of items) map.set(org.id, `${org.code} — ${org.name}`)
    return map
  }, [items])
  const parentLabelOf = useCallback(
    (org: Org) => (org.parentId ? parentNameById.get(org.parentId) : undefined),
    [parentNameById],
  )

  const orgColumns: AdminListColumn<Org>[] = [
    {
      key: 'code',
      label: messages.table.code,
      sortable: true,
      sortValue: (org) => org.code,
      className: 'font-mono font-medium',
      value: (org) => org.code,
    },
    {
      key: 'name',
      label: messages.table.name,
      sortable: true,
      sortValue: (org) => org.name,
      value: (org) => org.name,
    },
    {
      key: 'parent',
      label: messages.table.parent,
      value: (org) => (org.parentId ? (parentLabelOf(org) ?? org.parentId) : '—'),
    },
    {
      key: 'lock',
      label: messages.lock.column,
      render: (org) => (
        <OrgLockBadge
          lockLevel={org.lockLevel}
          effectiveLockLevel={org.effectiveLockLevel}
          locale={locale}
        />
      ),
    },
    {
      key: 'tenant',
      label: messages.detail.tenant,
      className: 'font-mono text-xs',
      value: (org) =>
        tenantNameById.get(org.tenantId) ?? org.tenantId,
    },
  ]

  const orgActions = (org: Org): RowActionItem[] => {
    const actions: RowActionItem[] = [
      { id: 'view', label: messages.table.view, icon: Eye, onClick: () => void openLoaded(org, 'view') },
    ]
    if (canUpdate) {
      actions.push({ id: 'edit', label: messages.table.edit, icon: Pencil, onClick: () => void openLoaded(org, 'edit') })
    }
    if (canLock) {
      LOCK_LEVEL_VALUES.filter((level) => level !== org.lockLevel).forEach((level, index) => {
        actions.push({
          id: `lock-${level}`,
          label: messages.lock.actions[level],
          icon: Lock,
          danger: level === ORG_LOCK_LEVEL.readWrite,
          separatorBefore: index === 0,
          onClick: () => requestLockChange(org, level),
        })
      })
    }
    return actions
  }

  const defaultTable = (
    <OrgTable
      items={pageItems}
      loading={loading}
      locale={locale}
      emptyMessage={messages.list.empty}
      onView={(org) => void openLoaded(org, 'view')}
      onEdit={canUpdate ? (org) => void openLoaded(org, 'edit') : undefined}
      onChangeLock={canLock ? requestLockChange : undefined}
      parentLabelOf={parentLabelOf}
    />
  )

  const paginationBar = (
    <ListPagination
      total={total}
      page={page}
      size={size}
      pageInput={pageInput}
      totalPages={totalPages}
      loading={loading}
      onPageChange={setPage}
      onSizeChange={setSize}
      onPageInputChange={setPageInput}
      onCommitPageInput={commitPageInput}
    />
  )

  const formTitle =
    formMode === 'create'
      ? messages.form.createTitle
      : formMode === 'edit'
        ? messages.form.editTitle
        : messages.form.viewTitle

  const dialogs = (
    <>
      <FeatureDialog
        open={formMode === 'create' || formMode === 'edit'}
        onClose={closeFormDialog}
        title={formTitle}
        size="md"
        onSubmit={onSaveForm}
        submitting={isSubmitting}
        submitLabel={formMode === 'create' ? messages.list.create : 'Lưu'}
      >
        <OrgForm
          register={register}
          control={control}
          errors={errors}
          tenantLabel={platformCatalog ? messages.form.tenant : undefined}
          tenantPlaceholder={platformCatalog ? messages.form.tenantPlaceholder : undefined}
          tenants={platformCatalog ? catalogTenants : undefined}
          tenantReadOnly={formMode === 'edit'}
          parentLabel={messages.form.parent}
          parentNoneLabel={messages.form.parentNone}
          parentHint={messages.form.parentHint}
          parents={
            formMode === 'edit'
              ? items.filter((org) => org.id === editingOrg?.parentId)
              : parentOptions
          }
          parentReadOnly={formMode === 'edit'}
          admin={formMode === 'create' ? messages.form.admin : undefined}
          codeLabel={`${messages.form.code} *`}
          codeReadOnly={formMode === 'edit'}
          nameLabel={`${messages.form.name} *`}
          codePlaceholder={messages.form.codePlaceholder}
          namePlaceholder={messages.form.namePlaceholder}
        />
      </FeatureDialog>

      <FeatureDialog
        open={formMode === 'view' && editingOrg != null}
        onClose={closeFormDialog}
        title={formTitle}
        size="md"
      >
        {editingOrg ? (
          <OrgDetailView
            org={editingOrg}
            locale={locale}
            tenantLabel={tenantNameById.get(editingOrg.tenantId)}
            parentLabel={parentLabelOf(editingOrg)}
          />
        ) : null}
      </FeatureDialog>

      <ConfirmDialog
        open={pendingLock != null}
        onClose={() => setPendingLock(null)}
        onConfirm={() => void confirmLockChange()}
        loading={changingLock}
        variant={pendingLock?.level === ORG_LOCK_LEVEL.readWrite ? 'danger' : 'primary'}
        title={messages.lock.confirmTitle}
        description={
          pendingLock
            ? `${pendingLock.org.code} — ${pendingLock.org.name}: ${messages.lock.levels[pendingLock.org.lockLevel]} → ${messages.lock.levels[pendingLock.level]}. ${messages.lock.hints[pendingLock.level]} ${messages.lock.takesEffect}`
            : undefined
        }
        confirmText={messages.lock.confirmText}
      />
    </>
  )

  const defaultContent = (
    <AdminList
      // Một bộ phân trang duy nhất (useListPagination): đổi bộ lọc → resetPage() về trang 1 cho cả bảng.
      items={pageItems}
      paging={{ total, page, size, onPageChange: setPage, onSizeChange: setSize }}
      columns={orgColumns}
      loading={loading}
      searchValue={searchInput}
      onSearchChange={setSearchInput}
      searchLabel={messages.list.searchPlaceholder}
      searchPlaceholder={messages.list.searchPlaceholder}
      emptyMessage={messages.list.empty}
      actionsFor={orgActions}
      extraActions={(
        <>
          {platformCatalog && catalogTenants.length > 0 ? (
            <select
              aria-label={messages.list.tenantFilter}
              className={`${fieldInputClass} h-10 sm:max-w-56`}
              value={tenantFilterId}
              onChange={(event) => {
                setTenantFilterId(event.target.value)
                resetPage()
              }}
            >
              <option value="">{messages.list.tenantFilterAll}</option>
              {catalogTenants.map((tenant) => (
                <option key={tenant.id} value={tenant.id}>
                  {tenant.code} — {tenant.name}
                </option>
              ))}
            </select>
          ) : null}
          <select
            aria-label={messages.lock.filterLabel}
            className={`${fieldInputClass} h-10 sm:max-w-56`}
            value={lockFilter}
            onChange={(event) => {
              const value = event.target.value
              changeLockFilter(LOCK_LEVEL_VALUES.find((level) => level === value) ?? 'all')
            }}
          >
            <option value="all">{messages.lock.filterAll}</option>
            {LOCK_LEVEL_VALUES.map((level) => (
              <option key={level} value={level}>
                {messages.lock.levels[level]}
              </option>
            ))}
          </select>
        </>
      )}
      primaryAction={(
        <>
          {headerActions}
          {canCreate ? (
            <Button type="button" unstyled className={btnPrimaryClass} onClick={openCreate}>
              <Plus className="size-4" />
              {messages.list.create}
            </Button>
          ) : null}
        </>
      )}
    />
  )

  const contentCtx: OrgListPageContentContext = {
    items: pageItems,
    total,
    loading,
    surface,
    searchInput,
    setSearchInput,
    lockFilter,
    setLockFilter: changeLockFilter,
    reload,
    openCreate,
    openEdit: (org) => void openLoaded(org, 'edit'),
    openView: (org) => void openLoaded(org, 'view'),
    requestLockChange,
    pendingLock,
    changingLock,
    cancelLockChange: () => setPendingLock(null),
    confirmLockChange,
    page,
    size,
    totalPages,
    DefaultToolbar: null,
    DefaultTable: defaultTable,
    DefaultPagination: paginationBar,
    DefaultDialogs: dialogs,
    DefaultContent: defaultContent,
  }

  const resolved = resolveOrgContent(content, contentCtx, defaultContent)

  const shellDescription = description ?? messages.list.description

  if (!withShell) {
    return (
      <>
        {resolved}
        {withDialogs ? dialogs : null}
      </>
    )
  }

  return (
    <>
      <OrgPageShell
        title={title ?? messages.routes.list}
        description={shellDescription}
        showHeader={false}
        className={className}
      >
        {resolved}
      </OrgPageShell>
      {withDialogs ? dialogs : null}
    </>
  )
}
