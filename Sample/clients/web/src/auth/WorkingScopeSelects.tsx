import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { ChevronDown, Undo2 } from 'lucide-react'
import { Select, getErrorMessage } from '@platform/core'
import {
  formatScopeLabel,
  getTokenScope,
  isScopeLocked,
  listAppScopeOrgs,
  listAppScopeTenants,
  type AppScopeOrg,
  type AppScopeTenant,
  type TokenScope,
} from './appScopeCatalog'
import { getLoginOrgId, getLoginTenantId, setLoginScope } from './loginScope'

type WorkingScopeSelectsProps = {
  /** Host mount lại nội dung sau khi phạm vi đổi (ShellAdminLayout đổi `contentKey`). */
  onChange: () => void
}

type ScopeOption = {
  value: string
  label: string
  disabled: boolean
}

const triggerClass =
  'flex h-9 w-full min-w-0 items-center justify-between gap-2 overflow-hidden rounded-lg border border-slate-200 bg-white px-3 text-left text-sm text-slate-800 shadow-sm outline-none hover:border-slate-300 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-60'

function toOption(item: AppScopeTenant | AppScopeOrg): ScopeOption {
  const locked = isScopeLocked(item)
  return {
    value: item.id,
    label: locked ? `${formatScopeLabel(item)} (khoá)` : formatScopeLabel(item),
    disabled: locked,
  }
}

function ScopeSelect({
  label,
  value,
  options,
  disabled,
  onChange,
}: {
  label: string
  value: string
  options: ScopeOption[]
  disabled?: boolean
  onChange: (value: string) => void
}) {
  const [open, setOpen] = useState(false)

  return (
    <div className="kit-admin-header-scope">
      <Select.Root
        value={value || undefined}
        open={open}
        options={options}
        optionLabel="label"
        optionValue="value"
        disabled={disabled || options.length === 0}
        onOpenChange={(event: { value: boolean }) => setOpen(event.value)}
        onValueChange={(event: { value?: unknown }) => {
          if (typeof event.value !== 'string' || !event.value) return
          // Mục khoá vẫn hiện để người biết tenant/org tồn tại, nhưng không chọn được (backend trả 97005).
          if (options.find((option) => option.value === event.value)?.disabled) return
          onChange(event.value)
        }}
      >
        <Select.Trigger type="button" aria-label={label} className={triggerClass}>
          <Select.Value placeholder={label} className="min-w-0 flex-1 truncate text-left" />
          <Select.Indicator className="inline-flex shrink-0 text-slate-500">
            <ChevronDown className="size-4" aria-hidden />
          </Select.Indicator>
        </Select.Trigger>
        <Select.Portal>
          <Select.Positioner className="z-[120]">
            <Select.Popup className="min-w-[var(--px-positioner-anchor-width)] overflow-hidden rounded-xl border border-slate-200 bg-white py-1 shadow-lg">
              <Select.List className="m-0 max-h-72 list-none overflow-auto p-0 outline-none">
                {options.map((option, index) => (
                  <Select.Option
                    key={option.value}
                    index={index}
                    disabled={option.disabled}
                    className="cursor-pointer px-3 py-2 text-sm text-slate-800 outline-none data-[focused]:bg-slate-50 data-[selected]:bg-teal-50 data-[selected]:font-medium data-[selected]:text-teal-800 data-[disabled]:cursor-not-allowed data-[disabled]:text-slate-400"
                  >
                    {option.label}
                  </Select.Option>
                ))}
              </Select.List>
            </Select.Popup>
          </Select.Positioner>
        </Select.Portal>
      </Select.Root>
    </div>
  )
}

/** Org đầu tiên hợp lệ của tenant; ưu tiên org đang có (đã lưu hoặc org gốc) nếu còn chọn được. */
function pickOrg(orgs: AppScopeOrg[], tenantId: string, preferred: readonly (string | null)[]): string {
  const candidates = orgs.filter((org) => org.tenantId === tenantId && !isScopeLocked(org))
  for (const id of preferred) {
    if (id && candidates.some((org) => org.id === id)) return id
  }
  return candidates[0]?.id ?? ''
}

/** Tenant đang lưu nếu còn hợp lệ, không thì tenant gốc của token, không thì tenant đầu tiên chưa khoá. */
function pickTenant(tenants: AppScopeTenant[], preferred: readonly (string | null)[]): string {
  const candidates = tenants.filter((tenant) => !isScopeLocked(tenant))
  for (const id of preferred) {
    if (id && candidates.some((tenant) => tenant.id === id)) return id
  }
  return candidates[0]?.id ?? ''
}

/**
 * Bộ chọn phạm vi App sau đăng nhập (ADR realm-scope-lock TH2): tenant của phiên + tenant con, org theo tenant đã chọn.
 * Nguồn là `/api/v1/app/tenants` và `/api/v1/app/orgs` (gọi với phạm vi gốc của token), không dùng catalog đăng nhập công khai.
 * Lựa chọn lưu ở `loginScope` (localStorage) để reload vẫn giữ; đăng xuất xoá qua `clearLoginScope('app')`.
 */
export function WorkingScopeSelects({ onChange }: WorkingScopeSelectsProps) {
  // Host truyền arrow mới mỗi render; giữ qua ref để effect nạp catalog không chạy lại.
  const onChangeRef = useRef(onChange)
  useEffect(() => {
    onChangeRef.current = onChange
  }, [onChange])
  const tokenScope = useMemo<TokenScope | null>(() => getTokenScope(), [])
  const [tenants, setTenants] = useState<AppScopeTenant[]>([])
  const [orgs, setOrgs] = useState<AppScopeOrg[]>([])
  const [tenantId, setTenantId] = useState(() => getLoginTenantId() ?? '')
  const [orgId, setOrgId] = useState(() => getLoginOrgId() ?? '')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const commit = useCallback((nextTenantId: string, nextOrgId: string) => {
    setTenantId(nextTenantId)
    setOrgId(nextOrgId)
    if (!nextTenantId || !nextOrgId) return
    if (getLoginTenantId() === nextTenantId && getLoginOrgId() === nextOrgId) return
    setLoginScope({ tenantId: nextTenantId, orgId: nextOrgId })
    onChangeRef.current()
  }, [])

  useEffect(() => {
    let cancelled = false
    void Promise.all([listAppScopeTenants(tokenScope), listAppScopeOrgs(tokenScope)])
      .then(([tenantRows, orgRows]) => {
        if (cancelled) return
        setTenants(tenantRows)
        setOrgs(orgRows)
        // Phạm vi đã lưu còn hợp lệ thì giữ; không thì về gốc của token để request App không bị 403.
        const resolvedTenant = pickTenant(tenantRows, [getLoginTenantId(), tokenScope?.tenantId ?? null])
        const resolvedOrg = pickOrg(orgRows, resolvedTenant, [getLoginOrgId(), tokenScope?.orgId ?? null])
        commit(resolvedTenant, resolvedOrg)
      })
      .catch((reason: unknown) => {
        if (cancelled) return
        setError(getErrorMessage(reason, 'Không tải được danh sách tenant/tổ chức.'))
      })
      .finally(() => {
        if (!cancelled) setLoading(false)
      })
    return () => {
      cancelled = true
    }
  }, [tokenScope, commit])

  const tenantOptions = useMemo(() => tenants.map(toOption), [tenants])
  const orgOptions = useMemo(
    () => orgs.filter((org) => org.tenantId === tenantId).map(toOption),
    [orgs, tenantId],
  )
  const currentTenant = tenants.find((tenant) => tenant.id === tenantId)
  const currentOrg = orgs.find((org) => org.id === orgId)
  const isChildTenant = Boolean(tokenScope && tenantId && tenantId !== tokenScope.tenantId)
  const canReset = Boolean(
    tokenScope && (tenantId !== tokenScope.tenantId || orgId !== tokenScope.orgId),
  )

  const handleTenant = (nextTenantId: string) => {
    if (nextTenantId === tenantId) return
    // Đổi tenant thì org cũ không còn thuộc tenant mới → về org đầu tiên hợp lệ (ưu tiên org gốc khi quay về tenant gốc).
    const preferredOrg = tokenScope && nextTenantId === tokenScope.tenantId ? tokenScope.orgId : null
    const nextOrgId = pickOrg(orgs, nextTenantId, [preferredOrg])
    if (!nextOrgId) {
      // Không có org hợp lệ thì không đổi: header cần đủ cả tenant + org, UI không được lệch phạm vi thật.
      setError('Tenant này không có tổ chức khả dụng để chuyển sang.')
      return
    }
    setError(null)
    commit(nextTenantId, nextOrgId)
  }

  const handleOrg = (nextOrgId: string) => {
    if (!tenantId || nextOrgId === orgId) return
    commit(tenantId, nextOrgId)
  }

  const handleReset = () => {
    if (!tokenScope) return
    commit(tokenScope.tenantId, tokenScope.orgId)
  }

  const workingLabel = currentTenant && currentOrg
    ? `Đang làm việc tại: ${formatScopeLabel(currentTenant)} / ${formatScopeLabel(currentOrg)}`
    : null

  return (
    <div className="flex min-w-0 flex-1 flex-col gap-0.5">
      <div className="kit-admin-header-scopes">
        <ScopeSelect
          label="Tenant"
          value={tenantId}
          options={tenantOptions}
          disabled={loading}
          onChange={handleTenant}
        />
        <ScopeSelect
          label="Tổ chức"
          value={orgId}
          options={orgOptions}
          disabled={loading || !tenantId}
          onChange={handleOrg}
        />
        {canReset ? (
          <button
            type="button"
            className="inline-flex h-9 shrink-0 items-center gap-1 whitespace-nowrap rounded-lg border border-slate-200 bg-white px-2.5 text-xs font-medium text-slate-700 hover:bg-slate-50"
            title="Đặt lại về tenant/tổ chức trong token đăng nhập"
            onClick={handleReset}
          >
            <Undo2 className="size-3.5" aria-hidden />
            Về phạm vi gốc
          </button>
        ) : null}
      </div>
      {error ? (
        <p role="alert" className="m-0 truncate text-[11px] leading-tight text-red-600" title={error}>
          {error}
        </p>
      ) : workingLabel ? (
        <p className="m-0 truncate text-[11px] leading-tight text-slate-500" title={workingLabel}>
          {workingLabel}
          {isChildTenant ? <span className="ml-1 font-medium text-teal-700">(tenant con)</span> : null}
        </p>
      ) : null}
    </div>
  )
}
