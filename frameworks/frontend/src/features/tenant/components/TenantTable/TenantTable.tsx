import { memo, useState, type ReactNode } from 'react'
import {
  ArrowDown,
  ArrowUp,
  ArrowUpDown,
  Eye,
  Lock,
  Pencil,
  X,
} from 'lucide-react'
import { Button } from 'primereact/button'
import { DataTable } from 'primereact/datatable'
import { InputText } from 'primereact/inputtext'
import { ProgressSpinner } from 'primereact/progressspinner'
import { Select } from 'primereact/select'
import { RowActions, type RowActionItem } from '../../../../common/RowActions'
import { getTenantMessages, type TenantLocale } from '../../localization'
import {
  TENANT_LOCK_LEVEL,
  TENANT_LOCK_LEVEL_OPTIONS,
  type Tenant,
  type TenantLockLevelValue,
} from '../../types'
import { TenantLockBadge } from '../TenantLockBadge'
import { btnTextClass } from '../fieldStyles'

export type TenantTableProps = {
  items: Tenant[]
  loading?: boolean
  emptyMessage?: string
  locale?: TenantLocale
  onView?: (tenant: Tenant) => void
  onEdit?: (tenant: Tenant) => void
  /** Chọn mức khoá mới cho tenant — page mở ConfirmDialog. Không truyền thì ẩn thao tác. */
  onChangeLock?: (tenant: Tenant, level: TenantLockLevelValue) => void
  className?: string
}

type FilterSlot = {
  value?: unknown
  onChange: (event: unknown, value: unknown, matchMode?: string) => void
  onClear?: (event: unknown) => void
}

const filterInputClass =
  'box-border mt-1.5 h-9 w-full min-w-[7rem] rounded-lg border border-solid border-slate-200 bg-white px-2.5 text-sm font-normal normal-case tracking-normal text-slate-800 shadow-sm outline-none transition-[border-color,box-shadow] placeholder:text-slate-400 hover:border-slate-300 focus:border-teal-600 focus:ring-2 focus:ring-teal-600/20'

const filterSelectTriggerClass =
  'mt-1.5 flex h-9 w-full min-w-[8rem] items-center justify-between gap-1 rounded-lg border border-solid border-slate-200 bg-white px-2.5 text-sm font-normal normal-case tracking-normal text-slate-800 shadow-sm outline-none transition hover:border-slate-300 focus-visible:border-teal-600 focus-visible:ring-2 focus-visible:ring-teal-600/20'

const LOCK_LEVEL_VALUES = TENANT_LOCK_LEVEL_OPTIONS.map((o) => o.value)

function isLockLevel(value: unknown): value is TenantLockLevelValue {
  return LOCK_LEVEL_VALUES.some((level) => level === value)
}

function TextColumnFilter({ value, onChange, onClear }: FilterSlot) {
  const text = value == null ? '' : String(value)
  return (
    <div className="relative">
      <InputText
        unstyled
        value={text}
        placeholder="Lọc…"
        className={filterInputClass}
        onChange={(e: { target: { value: string } }) => {
          const next = e.target.value
          onChange(e, next === '' ? null : next, 'contains')
        }}
      />
      {text ? (
        <button
          type="button"
          aria-label="Xóa lọc"
          className="absolute right-1.5 top-[calc(50%+3px)] inline-flex size-5 -translate-y-1/2 items-center justify-center rounded text-slate-400 hover:bg-slate-100 hover:text-slate-600"
          onClick={(e) => onClear?.(e)}
        >
          <X className="size-3.5" aria-hidden />
        </button>
      ) : null}
    </div>
  )
}

function LockColumnFilter({
  value,
  onChange,
  onClear,
  options,
}: FilterSlot & {
  options: Array<{ label: string; value: TenantLockLevelValue | '' }>
}) {
  const [open, setOpen] = useState(false)
  const selected = isLockLevel(value) ? value : ''

  return (
    <Select.Root
      value={selected}
      open={open}
      options={options}
      optionLabel="label"
      optionValue="value"
      onOpenChange={(e: { value: boolean }) => setOpen(e.value)}
      onValueChange={(e: { value?: unknown }) => {
        const next = e.value
        if (next === '' || next == null) {
          onClear?.(e)
          return
        }
        onChange(e, next, 'equals')
      }}
    >
      <Select.Trigger type="button" className={filterSelectTriggerClass}>
        <Select.Value placeholder="Tất cả" />
        <Select.Indicator className="text-slate-400">▾</Select.Indicator>
      </Select.Trigger>
      <Select.Portal>
        <Select.Positioner className="z-[200]">
          <Select.Popup className="min-w-[var(--px-positioner-anchor-width)] overflow-hidden rounded-xl border border-slate-200 bg-white py-1 shadow-lg">
            <Select.List className="m-0 list-none p-0 outline-none">
              {options.map((option, index) => (
                <Select.Option
                  key={String(option.value)}
                  index={index}
                  className="cursor-pointer px-3 py-2 text-sm text-slate-800 outline-none data-[focused]:bg-slate-50 data-[selected]:bg-teal-50 data-[selected]:font-medium data-[selected]:text-teal-800"
                >
                  {option.label}
                </Select.Option>
              ))}
            </Select.List>
          </Select.Popup>
        </Select.Positioner>
      </Select.Portal>
    </Select.Root>
  )
}

function HeaderWithFilter({
  label,
  sortField,
  align = 'left',
  children,
}: {
  label: string
  sortField?: string
  align?: 'left' | 'right'
  children?: ReactNode
}) {
  const title = sortField ? (
    <DataTable.Sort
      field={sortField}
      className="inline-flex w-full items-center gap-1 border-0 bg-transparent p-0 text-xs font-semibold uppercase tracking-wide text-mute outline-none transition hover:text-teal-800"
    >
      <span>{label}</span>
      <span className="inline-flex size-3.5 shrink-0 items-center justify-center text-slate-400">
        <DataTable.SortIndicator match="asc" className="text-teal-700">
          <ArrowUp className="size-3.5" aria-hidden />
        </DataTable.SortIndicator>
        <DataTable.SortIndicator match="desc" className="text-teal-700">
          <ArrowDown className="size-3.5" aria-hidden />
        </DataTable.SortIndicator>
        <DataTable.SortIndicator match="unsorted" className="opacity-50">
          <ArrowUpDown className="size-3.5" aria-hidden />
        </DataTable.SortIndicator>
      </span>
    </DataTable.Sort>
  ) : (
    <span className="block text-xs font-semibold uppercase tracking-wide text-mute">
      {label}
    </span>
  )

  return (
    <DataTable.THeadCell
      className={[
        'px-4 py-3 align-top',
        align === 'right' ? 'text-right' : 'text-left',
      ].join(' ')}
    >
      {title}
      {children}
    </DataTable.THeadCell>
  )
}

export const TenantTable = memo(function TenantTable({
  items,
  loading = false,
  emptyMessage = 'Không có dữ liệu',
  locale = 'vi',
  onView,
  onEdit,
  onChangeLock,
  className = '',
}: TenantTableProps) {
  const lockMessages = getTenantMessages(locale).lock
  const lockFilterOptions: Array<{
    label: string
    value: TenantLockLevelValue | ''
  }> = [
    { label: lockMessages.filterAll, value: '' },
    ...LOCK_LEVEL_VALUES.map((level) => ({
      label: lockMessages.levels[level],
      value: level,
    })),
  ]

  return (
    <DataTable.Root
      data={items}
      dataKey="id"
      loading={loading}
      removableSort
      className={[
        'relative overflow-hidden rounded-xl border border-line bg-white shadow-sm',
        className,
      ]
        .filter(Boolean)
        .join(' ')}
    >
      <DataTable.TableContainer className="overflow-x-auto">
        <DataTable.Table className="w-full min-w-[720px] border-collapse text-left text-sm">
          <DataTable.THead>
            <DataTable.THeadRow className="border-b border-line bg-slate-50/80">
              <HeaderWithFilter label="Mã" sortField="code">
                <DataTable.Filter field="code" display="row" dataType="text">
                  {(ctx: FilterSlot) => <TextColumnFilter {...ctx} />}
                </DataTable.Filter>
              </HeaderWithFilter>

              <HeaderWithFilter label="Tên" sortField="name">
                <DataTable.Filter field="name" display="row" dataType="text">
                  {(ctx: FilterSlot) => <TextColumnFilter {...ctx} />}
                </DataTable.Filter>
              </HeaderWithFilter>

              <HeaderWithFilter label={lockMessages.column} sortField="lockLevel">
                <DataTable.Filter field="lockLevel" display="row" dataType="text">
                  {(ctx: FilterSlot) => (
                    <LockColumnFilter {...ctx} options={lockFilterOptions} />
                  )}
                </DataTable.Filter>
              </HeaderWithFilter>

              <HeaderWithFilter label="Parent" sortField="parentId">
                <DataTable.Filter field="parentId" display="row" dataType="text">
                  {(ctx: FilterSlot) => <TextColumnFilter {...ctx} />}
                </DataTable.Filter>
              </HeaderWithFilter>

              <HeaderWithFilter label="Thao tác" align="right" />
            </DataTable.THeadRow>
          </DataTable.THead>

          <DataTable.TBody>
            {({ item }) => {
              const tenant = item as Tenant
              const lockActions: RowActionItem[] = onChangeLock
                ? LOCK_LEVEL_VALUES.filter((level) => level !== tenant.lockLevel).map(
                    (level) => ({
                      id: `lock-${level}`,
                      label: lockMessages.actions[level],
                      icon: Lock,
                      danger: level === TENANT_LOCK_LEVEL.readWrite,
                      onClick: () => onChangeLock(tenant, level),
                    }),
                  )
                : []
              return (
                <DataTable.Row className="border-b border-line/80 transition-colors last:border-b-0 hover:bg-teal-50/30">
                  <DataTable.Cell className="px-4 py-3">
                    <code className="rounded-md bg-slate-100 px-1.5 py-0.5 font-mono text-[13px] text-slate-800">
                      {tenant.code}
                    </code>
                  </DataTable.Cell>
                  <DataTable.Cell className="px-4 py-3 font-medium text-ink">
                    {tenant.name}
                  </DataTable.Cell>
                  <DataTable.Cell className="px-4 py-3">
                    <TenantLockBadge
                      lockLevel={tenant.lockLevel}
                      effectiveLockLevel={tenant.effectiveLockLevel}
                      locale={locale}
                    />
                  </DataTable.Cell>
                  <DataTable.Cell className="px-4 py-3 text-mute">
                    {tenant.parentId ? (
                      <code className="font-mono text-xs">
                        {tenant.parentId.slice(0, 8)}…
                      </code>
                    ) : (
                      '—'
                    )}
                  </DataTable.Cell>
                  <DataTable.Cell className="px-4 py-3">
                    <div className="flex flex-wrap items-center justify-end gap-0.5">
                      {onView ? (
                        <Button
                          type="button"
                          unstyled
                          className={btnTextClass}
                          aria-label="Xem"
                          onClick={() => onView(tenant)}
                        >
                          <Eye className="size-4" />
                        </Button>
                      ) : null}
                      {onEdit ? (
                        <Button
                          type="button"
                          unstyled
                          className={btnTextClass}
                          aria-label="Sửa"
                          onClick={() => onEdit(tenant)}
                        >
                          <Pencil className="size-4" />
                        </Button>
                      ) : null}
                      <RowActions
                        actions={lockActions}
                        ariaLabel={lockMessages.change}
                        triggerIcon={<Lock className="size-4" />}
                      />
                    </div>
                  </DataTable.Cell>
                </DataTable.Row>
              )
            }}
          </DataTable.TBody>

          <DataTable.EmptyTBody>
            <tr>
              <td
                colSpan={5}
                className="px-2 py-12 text-center"
              >
                {!loading ? (
                  <p className="m-0 text-sm text-mute">{emptyMessage}</p>
                ) : null}
              </td>
            </tr>
          </DataTable.EmptyTBody>
        </DataTable.Table>
      </DataTable.TableContainer>

      <DataTable.Loading className="absolute inset-0 flex flex-col items-center justify-center gap-3 bg-white/80">
        <ProgressSpinner.Root className="h-8 w-8">
          <ProgressSpinner.Track />
          <ProgressSpinner.Range />
        </ProgressSpinner.Root>
        <span className="text-sm text-mute">Đang tải danh sách…</span>
      </DataTable.Loading>
    </DataTable.Root>
  )
})
