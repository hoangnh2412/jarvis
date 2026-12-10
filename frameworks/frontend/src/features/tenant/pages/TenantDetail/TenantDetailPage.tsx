import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { ChevronDown, Lock, Pencil } from 'lucide-react'
import { Button } from 'primereact/button'
import { Card } from 'primereact/card'
import { ProgressSpinner } from 'primereact/progressspinner'
import ConfirmDialog from '../../../../common/ConfirmDialog'
import { RowActions, type RowActionItem } from '../../../../common/RowActions'
import { notify } from '../../../../common/Toaster'
import { getErrorMessage } from '../../../../lib/getErrorMessage'
import { TenantLockBadge } from '../../components/TenantLockBadge'
import { TenantPageShell } from '../../components/TenantPageShell'
import {
  btnOutlinedClass,
  btnPrimaryClass,
} from '../../components/fieldStyles'
import { getTenantMessages, type TenantLocale } from '../../localization'
import { TENANT_PERMISSIONS, hasTenantPermission } from '../../permission'
import { getTenantEditPath, navigateTenant } from '../../routes'
import { callGetTenant, callSetTenantLock } from '../../services'
import {
  TENANT_LOCK_LEVEL,
  TENANT_LOCK_LEVEL_OPTIONS,
  type Tenant,
  type TenantLockLevelValue,
} from '../../types'
import { unwrapTenant } from '../../utils/apiData'
import {
  resolveTenantContent,
  type TenantSlotContent,
} from '../../utils'
import { handleAction, type ActionProps } from '../../../../lib/handleAction'

const LOCK_LEVEL_VALUES = TENANT_LOCK_LEVEL_OPTIONS.map((o) => o.value)

export type TenantDetailPageContentContext = {
  tenant: Tenant | null
  loading: boolean
  reload: () => Promise<void>
  onEdit?: () => void
  /** Mở confirm đổi mức khoá (ConfirmDialog mặc định của kit) */
  requestLockChange: (level: TenantLockLevelValue) => void
  pendingLockLevel: TenantLockLevelValue | null
  changingLock: boolean
  cancelLockChange: () => void
  confirmLockChange: () => void | Promise<void>
  DefaultContent: ReactNode
}

export type TenantDetailPageProps = {
  /** Nếu không truyền `tenant`, page fetch qua `callGetTenant(tenantId)` */
  tenantId?: string
  tenant?: Tenant
  loading?: boolean
  locale?: TenantLocale
  title?: string
  description?: string
  className?: string
  onEdit?: () => void
  /** Action callback kiểu jQuery ajax cho đổi mức khoá */
  callback?: {
    /** Mặc định `PATCH v1/platform/tenants/{id}/lock` body `{ level }` */
    setLock?: ActionProps<
      { tenant: Tenant; level: TenantLockLevelValue },
      { id: string; level: TenantLockLevelValue }
    >
  }
  /**
   * `false` = không gắn navigate mặc định cho nút sửa.
   * @default true
   */
  useRoutes?: boolean
  /**
   * Mã quyền của người dùng (từ `/api/v1/me`). Có truyền thì ẩn Sửa / đổi khoá theo `Platform.Tenant.Update|Delete`;
   * không truyền = hiện hết. `*` / `System.All` = mọi quyền.
   */
  grants?: readonly string[]
  headerActions?: ReactNode
  content?: TenantSlotContent<TenantDetailPageContentContext>
  withShell?: boolean
  /**
   * `false` = không render ConfirmDialog đổi mức khoá mặc định.
   * @default true
   */
  withDialogs?: boolean
}

function MetaRow({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid grid-cols-1 gap-1 border-b border-line/70 py-3.5 last:border-b-0 sm:grid-cols-[160px_1fr] sm:gap-4">
      <dt className="text-sm font-medium text-mute">{label}</dt>
      <dd className="m-0 text-sm text-ink">{children}</dd>
    </div>
  )
}

export function TenantDetailPage({
  tenantId,
  tenant: tenantProp,
  loading: loadingProp,
  locale = 'vi',
  title,
  description,
  className,
  onEdit,
  callback,
  useRoutes = true,
  grants,
  headerActions,
  content,
  withShell = true,
  withDialogs = true,
}: TenantDetailPageProps) {
  const messages = getTenantMessages(locale)
  const controlled = tenantProp != null
  // Không truyền grants = hiện hết để host khác không gãy.
  const canUpdate = !grants || hasTenantPermission(grants, TENANT_PERMISSIONS.update)
  const canLock = !grants || hasTenantPermission(grants, TENANT_PERMISSIONS.lock)

  const [internalTenant, setInternalTenant] = useState<Tenant | null>(null)
  const [internalLoading, setInternalLoading] = useState(
    !controlled && Boolean(tenantId),
  )
  const [pendingLockLevel, setPendingLockLevel] =
    useState<TenantLockLevelValue | null>(null)
  const [changingLock, setChangingLock] = useState(false)

  const tenant = controlled ? tenantProp : internalTenant
  const loading = controlled ? Boolean(loadingProp) : internalLoading

  const reload = useCallback(async () => {
    if (controlled || !tenantId) return
    setInternalLoading(true)
    try {
      const res = await callGetTenant(tenantId)
      setInternalTenant(unwrapTenant(res))
    } catch (error) {
      notify.error(getErrorMessage(error, messages.form.loadError))
    } finally {
      setInternalLoading(false)
    }
  }, [controlled, tenantId, messages.form.loadError])

  useEffect(() => {
    if (!controlled && tenantId) {
      void reload()
    }
  }, [controlled, tenantId, reload])

  const handleConfirmLock = async () => {
    if (!tenant || !pendingLockLevel) return
    setChangingLock(true)
    try {
      const outcome = await handleAction({
        ctx: { tenant, level: pendingLockLevel },
        callback: callback?.setLock,
        defaultSubmit: async ({ id, level }) => {
          await callSetTenantLock(id, level)
        },
        getPayload: ({ tenant: current, level }) => ({ id: current.id, level }),
        onSuccess: async () => {
          setPendingLockLevel(null)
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

  const tenantIdForNav = tenant?.id ?? tenantId

  const handleEdit = canUpdate
    ? onEdit ??
      (useRoutes && tenantIdForNav
        ? () => navigateTenant(getTenantEditPath(tenantIdForNav))
        : undefined)
    : undefined

  const lockActions: RowActionItem[] = tenant && canLock
    ? LOCK_LEVEL_VALUES.filter((level) => level !== tenant.lockLevel).map(
        (level) => ({
          id: `lock-${level}`,
          label: messages.lock.actions[level],
          icon: Lock,
          danger: level === TENANT_LOCK_LEVEL.readWrite,
          onClick: () => setPendingLockLevel(level),
        }),
      )
    : []

  const defaultContent =
    loading || !tenant ? (
      <div className="flex min-h-[200px] flex-col items-center justify-center gap-3 text-sm text-mute">
        <ProgressSpinner.Root className="h-8 w-8">
          <ProgressSpinner.Track />
          <ProgressSpinner.Range />
        </ProgressSpinner.Root>
        Đang tải…
      </div>
    ) : (
      <Card.Root className="overflow-hidden rounded-xl border border-line bg-white shadow-sm">
        <Card.Header className="border-b border-line px-5 py-4">
          <Card.Title className="m-0 text-base font-semibold tracking-tight text-ink">
            Thông tin tenant
          </Card.Title>
        </Card.Header>
        <Card.Body className="px-5">
          <dl className="m-0">
            <MetaRow label="Mã">
              <code className="rounded-md bg-slate-100 px-1.5 py-0.5 font-mono text-[13px]">
                {tenant.code}
              </code>
            </MetaRow>
            <MetaRow label="Tên">{tenant.name}</MetaRow>
            <MetaRow label={messages.lock.own}>
              <TenantLockBadge lockLevel={tenant.lockLevel} locale={locale} />
            </MetaRow>
            <MetaRow label={messages.lock.effective}>
              <span className="inline-flex flex-wrap items-center gap-2">
                <TenantLockBadge
                  lockLevel={tenant.effectiveLockLevel}
                  locale={locale}
                />
                {tenant.effectiveLockLevel !== tenant.lockLevel ? (
                  <span className="text-xs text-mute">
                    ({messages.lock.inherited})
                  </span>
                ) : null}
              </span>
            </MetaRow>
            <MetaRow label="Parent ID">
              {tenant.parentId ? (
                <code className="font-mono text-xs">{tenant.parentId}</code>
              ) : (
                '—'
              )}
            </MetaRow>
            <MetaRow label="Tạo lúc">
              {tenant.createdAt
                ? new Date(tenant.createdAt).toLocaleString()
                : '—'}
            </MetaRow>
            <MetaRow label="Cập nhật">
              {tenant.updatedAt
                ? new Date(tenant.updatedAt).toLocaleString()
                : '—'}
            </MetaRow>
          </dl>
        </Card.Body>
      </Card.Root>
    )

  const contentCtx: TenantDetailPageContentContext = {
    tenant,
    loading,
    reload,
    onEdit: handleEdit,
    requestLockChange: (level) => setPendingLockLevel(level),
    pendingLockLevel,
    changingLock,
    cancelLockChange: () => setPendingLockLevel(null),
    confirmLockChange: handleConfirmLock,
    DefaultContent: defaultContent,
  }

  const resolved = resolveTenantContent(content, contentCtx, defaultContent)

  const dialog = (
    <ConfirmDialog
      open={pendingLockLevel != null}
      onClose={() => setPendingLockLevel(null)}
      onConfirm={() => void handleConfirmLock()}
      loading={changingLock}
      variant={
        pendingLockLevel === TENANT_LOCK_LEVEL.readWrite ? 'danger' : 'primary'
      }
      title={messages.lock.confirmTitle}
      description={
        tenant && pendingLockLevel
          ? `Tenant 「${tenant.code}」: ${messages.lock.levels[tenant.lockLevel]} → ${messages.lock.levels[pendingLockLevel]}. ${messages.lock.hints[pendingLockLevel]} ${messages.lock.takesEffect}`
          : undefined
      }
      confirmText={messages.lock.confirmText}
    />
  )

  const actions = (
    <>
      {headerActions}
      {tenant && canLock ? (
        <RowActions
          actions={lockActions}
          ariaLabel={messages.lock.change}
          triggerClassName={btnOutlinedClass}
          triggerIcon={(
            <>
              <Lock className="size-4" />
              {messages.lock.change}
              <ChevronDown className="size-4" />
            </>
          )}
        />
      ) : null}
      {handleEdit && (
        <Button
          type="button"
          unstyled
          className={btnPrimaryClass}
          onClick={handleEdit}
        >
          <Pencil className="size-4" />
          Sửa
        </Button>
      )}
    </>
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
        title={title ?? tenant?.name ?? messages.routes.detail}
        description={description ?? messages.routes.detail}
        headerActions={actions}
        className={className}
      >
        {resolved}
      </TenantPageShell>
      {withDialogs ? dialog : null}
    </>
  )
}
