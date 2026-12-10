import {
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { Eye, Filter, Lock, Pencil, Plus } from 'lucide-react'
import { Button } from 'primereact/button'
import { AdminList, type AdminListColumn, type RowActionItem } from '../../../../common/AdminList'
import ConfirmDialog from '../../../../common/ConfirmDialog'
import {
  DEFAULT_LIST_PAGE_SIZE_OPTIONS,
  ListPagination,
  useListPagination,
} from '../../../../common/ListPagination'
import { notify } from '../../../../common/Toaster'
import { getErrorMessage } from '../../../../lib/getErrorMessage'
import {
  QueryBuilder,
  callGetCompanyEmployees,
  parseFilterInput,
  prepareEmployeeFilter,
  toFilterJson,
  toFilterParams,
  toPagedListParams,
  useQueryBuilderState,
  type FilterAst,
  type FilterParams,
} from '../../../queryBuilder'
import { TenantLockBadge } from '../../components/TenantLockBadge'
import { TenantPageShell } from '../../components/TenantPageShell'
import { TenantTable } from '../../components/TenantTable'
import {
  btnOutlinedClass,
  btnPrimaryClass,
} from '../../components/fieldStyles'
import { getTenantMessages, type TenantLocale } from '../../localization'
import { TENANT_PERMISSIONS, hasTenantPermission } from '../../permission'
import { callGetTenantList, callSetTenantLock } from '../../services'
import {
  getTenantCreatePath,
  getTenantDetailPath,
  getTenantEditPath,
  navigateTenant,
} from '../../routes'
import {
  TENANT_LOCK_LEVEL,
  TENANT_LOCK_LEVEL_OPTIONS,
  type GetTenantListParams,
  type Tenant,
  type TenantLockLevelValue,
} from '../../types'
import { unwrapTenantListResult } from '../../utils/apiData'
import {
  resolveTenantContent,
  type TenantSlotContent,
} from '../../utils'
import { handleAction, type ActionProps } from '../../../../lib/handleAction'

/** Yêu cầu đổi mức khoá đang chờ xác nhận */
export type TenantPendingLock = {
  tenant: Tenant
  level: TenantLockLevelValue
}

const LOCK_LEVEL_VALUES = TENANT_LOCK_LEVEL_OPTIONS.map((o) => o.value)

export type TenantListPageContentContext = {
  /** Data */
  items: Tenant[]
  total: number
  loading: boolean
  query: GetTenantListParams
  totalPages: number

  /** Filter / pagination state */
  searchInput: string
  search: string
  lockFilter: TenantLockLevelValue | 'all'
  page: number
  size: number
  pageInput: string
  lockOptions: { label: string; value: TenantLockLevelValue | 'all' }[]
  pageSizeOptions: { label: string; value: number }[]
  /** Applied QueryBuilder AST (UI); wire `query.filter` is JSON string */
  filterAst: FilterAst | null
  filterParams: FilterParams
  applyFilter: () => void
  clearFilter: () => void

  /** Filter / pagination setters */
  setSearchInput: (value: string) => void
  setLockFilter: (value: TenantLockLevelValue | 'all') => void
  setPage: (page: number) => void
  setSize: (size: number) => void
  setPageInput: (value: string) => void
  commitPageInput: () => void

  /** Data */
  fetchTenants: () => Promise<void>
  reload: () => Promise<void>

  /** Actions — gắn vào UI custom */
  onCreate?: () => void
  onView?: (tenant: Tenant) => void
  onEdit?: (tenant: Tenant) => void
  /** Mở confirm đổi mức khoá (ConfirmDialog mặc định của kit) */
  requestLockChange: (tenant: Tenant, level: TenantLockLevelValue) => void
  pendingLock: TenantPendingLock | null
  changingLock: boolean
  cancelLockChange: () => void
  confirmLockChange: () => void | Promise<void>

  /** UI mặc định (có thể tái sử dụng từng phần) */
  DefaultToolbar: ReactNode
  DefaultTable: ReactNode
  DefaultPagination: ReactNode
  DefaultContent: ReactNode
}

export type TenantListPageProps = {
  /** Nếu không truyền, page tự fetch qua `callGetTenantList` */
  items?: Tenant[]
  loading?: boolean
  /** Tổng số bản ghi (khi controlled + pagination UI) */
  total?: number
  /** Prefill / override query ban đầu */
  initialQuery?: Partial<GetTenantListParams>
  /** Page size mặc định — query `?size=` */
  defaultPageSize?: number
  locale?: TenantLocale
  title?: string
  description?: string
  className?: string
  onCreate?: () => void
  onView?: (tenant: Tenant) => void
  onEdit?: (tenant: Tenant) => void
  /**
   * `false` = ẩn nút tạo / không gắn navigate mặc định cho view/edit.
   * @default true
   */
  useRoutes?: boolean
  /**
   * Mã quyền của người dùng (từ `/api/v1/me`). Có truyền thì ẩn nút theo `Platform.Tenant.Create|Update|Delete`;
   * không truyền = hiện hết (host cũ không gãy). `*` / `System.All` = mọi quyền.
   */
  grants?: readonly string[]
  /**
   * Action callback kiểu jQuery ajax: `before` / `onSubmit` / `success` / `error` / `complete`.
   */
  callback?: {
    /** Đổi mức khoá — mặc định `PATCH v1/platform/tenants/{id}/lock` body `{ level }` */
    setLock?: ActionProps<
      { tenant: Tenant; level: TenantLockLevelValue },
      { id: string; level: TenantLockLevelValue }
    >
  }
  /**
   * Hiện QueryBuilder phía trên toolbar (fake fields / API fields).
   * @default true
   */
  withQueryBuilder?: boolean
  /** Gọi khi query (search/page/size/lockLevel/filter) đổi — dùng khi controlled. Host giữ tham chiếu ổn định. */
  onQueryChange?: (query: GetTenantListParams) => void
  headerActions?: ReactNode
  content?: TenantSlotContent<TenantListPageContentContext>
  withShell?: boolean
  /**
   * `false` = không render ConfirmDialog đổi mức khoá mặc định.
   * Dùng khi custom confirm qua `content` (`pendingLock` / `confirmLockChange`).
   * @default true
   */
  withDialogs?: boolean
}

function buildQuery(input: {
  search: string
  lockFilter: TenantLockLevelValue | 'all'
  page: number
  size: number
  filter?: FilterAst | string | null
  sort?: string | null
  columns?: string | null
}): GetTenantListParams {
  const query: GetTenantListParams = {
    page: input.page,
    size: input.size,
  }
  const search = input.search.trim()
  if (search) query.search = search
  if (input.lockFilter !== 'all') query.lockLevel = input.lockFilter

  const ast =
    typeof input.filter === 'string'
      ? parseFilterInput(input.filter)
      : input.filter ?? null
  const filterJson = toFilterJson(ast)
  if (filterJson) query.filter = filterJson

  const sort = input.sort?.trim()
  if (sort) query.sort = sort
  const columns = input.columns?.trim()
  if (columns) query.columns = columns

  return query
}

export function TenantListPage({
  items: itemsProp,
  loading: loadingProp,
  total: totalProp,
  initialQuery,
  defaultPageSize = 10,
  locale = 'vi',
  title,
  description,
  className,
  onCreate,
  onView,
  onEdit,
  useRoutes = true,
  grants,
  callback,
  onQueryChange,
  headerActions,
  content,
  withShell = true,
  withDialogs = true,
  withQueryBuilder = true,
}: TenantListPageProps) {
  const messages = getTenantMessages(locale)
  const controlled = itemsProp != null
  // Không truyền grants = hiện hết để host khác không gãy.
  const canCreate = !grants || hasTenantPermission(grants, TENANT_PERMISSIONS.create)
  const canUpdate = !grants || hasTenantPermission(grants, TENANT_PERMISSIONS.update)
  const canLock = !grants || hasTenantPermission(grants, TENANT_PERMISSIONS.lock)

  const [internalItems, setInternalItems] = useState<Tenant[]>([])
  const requestSeq = useRef(0)
  const [internalTotal, setInternalTotal] = useState(0)
  const [internalLoading, setInternalLoading] = useState(!controlled)
  const [loadError, setLoadError] = useState<string | null>(null)

  const [searchInput, setSearchInput] = useState(initialQuery?.search ?? '')
  const [search, setSearch] = useState(initialQuery?.search ?? '')
  const [lockFilter, setLockFilter] = useState<TenantLockLevelValue | 'all'>(
    initialQuery?.lockLevel ?? 'all',
  )
  const [appliedFilter, setAppliedFilter] = useState<FilterAst | null>(() =>
    parseFilterInput(initialQuery?.filter),
  )
  const [testingEmployees, setTestingEmployees] = useState(false)

  const items = controlled ? itemsProp : internalItems
  const total = controlled ? (totalProp ?? items.length) : internalTotal
  const loading = controlled ? Boolean(loadingProp) : internalLoading

  const pagination = useListPagination({
    total,
    initialPage: initialQuery?.page ?? 1,
    initialSize: initialQuery?.size ?? defaultPageSize,
  })
  const {
    page,
    size,
    pageInput,
    totalPages,
    setPage,
    setSize,
    setPageInput,
    commitPageInput,
  } = pagination

  const qb = useQueryBuilderState({
    loadFields: withQueryBuilder,
    fieldsMode: 'employees',
    initialAst: initialQuery?.filter ?? null,
    initialSort: initialQuery?.sort ?? '',
    initialColumns: initialQuery?.columns ?? '',
  })

  const [pendingLock, setPendingLock] = useState<TenantPendingLock | null>(null)
  const [changingLock, setChangingLock] = useState(false)

  // QueryBuilder filter dùng test company/employees APIs — không gửi vào tenant list
  const query = buildQuery({
    search,
    lockFilter,
    page,
    size,
    filter: null,
  })

  // Debounce search → backend
  useEffect(() => {
    const timer = window.setTimeout(() => {
      if (searchInput === search) return
      setSearch(searchInput)
      setPage(1)
    }, 350)
    return () => window.clearTimeout(timer)
  }, [searchInput, search])

  const fetchTenants = useCallback(async () => {
    const nextQuery = buildQuery({
      search,
      lockFilter,
      page,
      size,
      filter: null,
    })
    if (controlled) {
      onQueryChange?.(nextQuery)
      return
    }
    // Bộ đếm chặn response cũ đè kết quả mới khi đổi bộ lọc / gõ tìm liên tiếp.
    const seq = requestSeq.current + 1
    requestSeq.current = seq
    setInternalLoading(true)
    setLoadError(null)
    try {
      const res = await callGetTenantList(nextQuery)
      if (seq !== requestSeq.current) return
      const result = unwrapTenantListResult(res)
      setInternalItems(result.items)
      setInternalTotal(result.total)
    } catch (error) {
      if (seq !== requestSeq.current) return
      const message = getErrorMessage(error, messages.form.loadError)
      setLoadError(message)
      notify.error(message)
    } finally {
      if (seq === requestSeq.current) setInternalLoading(false)
    }
  }, [
    controlled,
    search,
    lockFilter,
    page,
    size,
    onQueryChange,
    messages.form.loadError,
  ])

  useEffect(() => {
    fetchTenants()
  }, [fetchTenants])

  const applyFilter = useCallback(async () => {
    const { ast, validation } = qb.deriveFilter()
    if (!validation.ok) {
      notify.error(validation.message)
      return
    }
    setAppliedFilter(ast)
    setPage(1)

    const prepared = prepareEmployeeFilter(ast)
    const params = toPagedListParams({
      page: 1,
      size,
      ast: prepared.requestAst,
      sort: qb.sort || null,
      columns: qb.columns || null,
    })

    setTestingEmployees(true)
    try {
      const res = await callGetCompanyEmployees(params)

      const raw = (res.data ?? {}) as Record<string, unknown>
      const total = Number(raw.total ?? raw.Total ?? 0)
      const items = Array.isArray(raw.items)
        ? raw.items
        : Array.isArray(raw.Items)
          ? raw.Items
          : []

      console.log('[TenantList] Company employees API', {
        api: 'GET /api/v1/company/employees',
        params,
        filterAst: prepared.filterAst,
        requestAst: prepared.requestAst,
        apiAst: prepared.serverAst,
        total,
        items,
        response: res.data,
      })
      notify.success(`employees: ${total} bản ghi`)
    } catch (error) {
      notify.error(getErrorMessage(error, 'Gọi API company/employees thất bại'))
      console.error('[TenantList] Company employees API error', error)
    } finally {
      setTestingEmployees(false)
    }
  }, [qb.deriveFilter, qb.sort, qb.columns, size])

  const clearFilter = useCallback(() => {
    qb.reset()
    setAppliedFilter(null)
    setPage(1)
    console.log('[TenantList] QueryBuilder cleared')
  }, [qb.reset])

  const handleConfirmLock = async () => {
    if (!pendingLock) return
    setChangingLock(true)
    try {
      const outcome = await handleAction({
        ctx: { tenant: pendingLock.tenant, level: pendingLock.level },
        callback: callback?.setLock,
        defaultSubmit: async ({ id, level }) => {
          await callSetTenantLock(id, level)
        },
        getPayload: ({ tenant, level }) => ({ id: tenant.id, level }),
        onSuccess: async () => {
          setPendingLock(null)
          await fetchTenants()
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

  const requestLockChange = (tenant: Tenant, level: TenantLockLevelValue) =>
    setPendingLock({ tenant, level })

  const lockOptions: { label: string; value: TenantLockLevelValue | 'all' }[] = [
    { label: messages.lock.filterAll, value: 'all' },
    ...LOCK_LEVEL_VALUES.map((level) => ({
      label: messages.lock.levels[level],
      value: level,
    })),
  ]

  const handleCreate = canCreate
    ? onCreate ??
      (useRoutes ? () => navigateTenant(getTenantCreatePath()) : undefined)
    : undefined

  const handleView =
    onView ??
    (useRoutes
      ? (tenant: Tenant) => navigateTenant(getTenantDetailPath(tenant.id))
      : undefined)

  const handleEdit = canUpdate
    ? onEdit ??
      (useRoutes
        ? (tenant: Tenant) => navigateTenant(getTenantEditPath(tenant.id))
        : undefined)
    : undefined

  const appliedFilterParams = useMemo((): FilterParams => {
    if (!appliedFilter) return toFilterParams(null)
    try {
      return { filter: toFilterJson(appliedFilter) }
    } catch {
      return toFilterParams(null)
    }
  }, [appliedFilter])

  // `/platform/tenants` trả cả mảng (không nhận page/size) → cắt trang ở client; controlled thì host đã cắt sẵn.
  const pageItems = useMemo(
    () => (controlled ? items : items.slice((page - 1) * size, page * size)),
    [controlled, items, page, size],
  )

  const defaultTable = (
    <TenantTable
      items={pageItems}
      loading={loading}
      emptyMessage={loadError ?? messages.list.empty}
      locale={locale}
      onView={handleView}
      onEdit={handleEdit}
      onChangeLock={canLock ? requestLockChange : undefined}
    />
  )

  const toolbar = (
    <div className="mb-4 flex flex-col gap-3">
      {withQueryBuilder ? (
        <div className="overflow-hidden rounded-2xl border border-slate-200/90 bg-white shadow-[0_1px_3px_rgba(15,23,42,0.06)]">
          <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 bg-gradient-to-r from-slate-50 to-white px-4 py-3">
            <div className="min-w-0">
              <p className="m-0 text-sm font-semibold text-slate-900">
                Bộ lọc nâng cao
              </p>
            </div>
            <div className="flex flex-wrap items-center gap-2">
              <Button
                type="button"
                unstyled
                className={btnOutlinedClass}
                onClick={clearFilter}
                disabled={qb.loadingFields || testingEmployees}
              >
                Xóa
              </Button>
              <Button
                type="button"
                unstyled
                className={btnPrimaryClass}
                onClick={() => void applyFilter()}
                disabled={qb.loadingFields || testingEmployees}
              >
                <Filter className="size-4" />
                {testingEmployees ? 'Đang gọi API…' : 'Áp dụng'}
              </Button>
            </div>
          </div>
          <div className="p-3 sm:p-4">
            {qb.loadingFields ? (
              <div className="flex h-24 items-center justify-center rounded-xl border border-dashed border-slate-200 bg-slate-50/70 text-sm text-slate-500">
                Đang tải…
              </div>
            ) : (
              <QueryBuilder
                fields={qb.fields}
                query={qb.query}
                onQueryChange={qb.setQuery}
              />
            )}
          </div>
        </div>
      ) : null}

      
    </div>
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

  const tenantColumns: AdminListColumn<Tenant>[] = [
    {
      key: 'code',
      label: 'Mã',
      sortable: true,
      sortValue: (tenant) => tenant.code,
      className: 'font-mono font-medium',
      value: (tenant) => tenant.code,
    },
    {
      key: 'name',
      label: 'Tên',
      sortable: true,
      sortValue: (tenant) => tenant.name,
      value: (tenant) => tenant.name,
    },
    {
      key: 'lock',
      label: messages.lock.column,
      render: (tenant) => (
        <TenantLockBadge
          lockLevel={tenant.lockLevel}
          effectiveLockLevel={tenant.effectiveLockLevel}
          locale={locale}
        />
      ),
    },
    {
      key: 'parentId',
      label: 'Parent',
      className: 'font-mono text-xs',
      value: (tenant) => tenant.parentId ?? '—',
    },
  ]

  const tenantActions = (tenant: Tenant): RowActionItem[] => {
    const actions: RowActionItem[] = []
    if (handleView) {
      actions.push({ id: 'view', label: 'Xem', icon: Eye, onClick: () => handleView(tenant) })
    }
    if (handleEdit) {
      actions.push({ id: 'edit', label: 'Sửa', icon: Pencil, onClick: () => handleEdit(tenant) })
    }
    if (!canLock) return actions
    LOCK_LEVEL_VALUES.filter((level) => level !== tenant.lockLevel).forEach(
      (level, index) => {
        actions.push({
          id: `lock-${level}`,
          label: messages.lock.actions[level],
          icon: Lock,
          danger: level === TENANT_LOCK_LEVEL.readWrite,
          separatorBefore: index === 0 && actions.length > 0,
          onClick: () => requestLockChange(tenant, level),
        })
      },
    )
    return actions
  }

  const defaultContent = (
    <>
      {toolbar}
      <AdminList
        // `paging` báo AdminList dữ liệu đã cắt trang sẵn (`pageItems`).
        items={pageItems}
        columns={tenantColumns}
        loading={loading}
        searchValue={searchInput}
        onSearchChange={setSearchInput}
        searchLabel={messages.list.searchPlaceholder}
        searchPlaceholder={messages.list.searchPlaceholder}
        emptyMessage={loadError ?? messages.list.empty}
        actionsFor={tenantActions}
        paging={{ total, page, size, onPageChange: setPage, onSizeChange: setSize }}
        extraActions={(
          <select
            aria-label={messages.lock.filterLabel}
            className="h-10 rounded-lg border border-slate-200 bg-white px-3 text-sm"
            value={lockFilter}
            onChange={(event) => {
              const value = event.target.value
              const next = LOCK_LEVEL_VALUES.find((level) => level === value)
              setLockFilter(next ?? 'all')
              setPage(1)
            }}
          >
            {lockOptions.map((option) => (
              <option key={option.value} value={option.value}>{option.label}</option>
            ))}
          </select>
        )}
        primaryAction={(
          <>
            {headerActions}
            {handleCreate ? (
              <Button type="button" unstyled className={btnPrimaryClass} onClick={handleCreate}>
                <Plus className="size-4" />
                {messages.list.create}
              </Button>
            ) : null}
          </>
        )}
      />
    </>
  )

  const contentCtx: TenantListPageContentContext = {
    items,
    total,
    loading,
    query,
    totalPages,
    searchInput,
    search,
    lockFilter,
    page,
    size,
    pageInput,
    lockOptions,
    pageSizeOptions: [...DEFAULT_LIST_PAGE_SIZE_OPTIONS],
    filterAst: appliedFilter,
    filterParams: appliedFilterParams,
    applyFilter,
    clearFilter,
    setSearchInput,
    setLockFilter: (value) => {
      setLockFilter(value)
      setPage(1)
    },
    setPage,
    setSize: (value) => {
      setSize(value)
      setPage(1)
    },
    setPageInput,
    commitPageInput,
    fetchTenants,
    reload: fetchTenants,
    onCreate: handleCreate,
    onView: handleView,
    onEdit: handleEdit,
    requestLockChange,
    pendingLock,
    changingLock,
    cancelLockChange: () => setPendingLock(null),
    confirmLockChange: handleConfirmLock,
    DefaultToolbar: toolbar,
    DefaultTable: defaultTable,
    DefaultPagination: paginationBar,
    DefaultContent: defaultContent,
  }

  const resolved = resolveTenantContent(content, contentCtx, defaultContent)

  const dialog = (
    <ConfirmDialog
      open={Boolean(pendingLock)}
      onClose={() => setPendingLock(null)}
      onConfirm={() => void handleConfirmLock()}
      loading={changingLock}
      variant={
        pendingLock?.level === TENANT_LOCK_LEVEL.readWrite ? 'danger' : 'primary'
      }
      title={messages.lock.confirmTitle}
      description={
        pendingLock
          ? `Tenant 「${pendingLock.tenant.code}」: ${messages.lock.levels[pendingLock.tenant.lockLevel]} → ${messages.lock.levels[pendingLock.level]}. ${messages.lock.hints[pendingLock.level]} ${messages.lock.takesEffect}`
          : undefined
      }
      confirmText={messages.lock.confirmText}
    />
  )

  if (!withShell) {
    return (
      <>
        {resolved}
        {withDialogs ? dialog : null}
      </>
    )
  }

  return (
    <>
      <TenantPageShell
        title={title ?? messages.routes.list}
        description={description ?? messages.list.description}
        showHeader={false}
        className={className}
      >
        {resolved}
      </TenantPageShell>
      {withDialogs ? dialog : null}
    </>
  )
}
