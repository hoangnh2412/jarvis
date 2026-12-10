import { Tag } from 'primereact/tag'
import { getTenantMessages, type TenantLocale } from '../../localization'
import { TENANT_LOCK_LEVEL, type TenantLockLevelValue } from '../../types'

export type TenantLockBadgeProps = {
  /** Mức khoá riêng của tenant */
  lockLevel: TenantLockLevelValue
  /** Mức khoá thật — khác mức riêng thì hiện thêm mức thật (lan từ tenant cha) */
  effectiveLockLevel?: TenantLockLevelValue
  locale?: TenantLocale
  className?: string
}

const LOCK_TONE: Record<
  TenantLockLevelValue,
  { severity: 'success' | 'warn' | 'danger'; tag: string; dot: string }
> = {
  [TENANT_LOCK_LEVEL.none]: {
    severity: 'success',
    tag: 'bg-teal-50 text-teal-800',
    dot: 'bg-teal-600',
  },
  [TENANT_LOCK_LEVEL.write]: {
    severity: 'warn',
    tag: 'bg-amber-50 text-amber-800',
    dot: 'bg-amber-500',
  },
  [TENANT_LOCK_LEVEL.readWrite]: {
    severity: 'danger',
    tag: 'bg-red-50 text-red-700',
    dot: 'bg-red-600',
  },
}

function LockTag({
  level,
  label,
}: {
  level: TenantLockLevelValue
  label: string
}) {
  const tone = LOCK_TONE[level]
  return (
    <Tag
      severity={tone.severity}
      rounded
      className={`inline-flex items-center gap-1.5 px-2.5 py-1 text-xs font-medium tracking-wide ${tone.tag}`}
    >
      <span className={`size-1.5 rounded-full ${tone.dot}`} aria-hidden />
      {label}
    </Tag>
  )
}

/** Hiển thị mức khoá riêng; mức thật khác mức riêng thì thêm dòng mức thật (khoá lan từ cha). */
export function TenantLockBadge({
  lockLevel,
  effectiveLockLevel,
  locale = 'vi',
  className = '',
}: TenantLockBadgeProps) {
  const messages = getTenantMessages(locale).lock
  const inherited =
    effectiveLockLevel != null && effectiveLockLevel !== lockLevel
      ? effectiveLockLevel
      : null

  return (
    <span
      className={['inline-flex flex-col items-start gap-1', className]
        .filter(Boolean)
        .join(' ')}
    >
      <LockTag level={lockLevel} label={messages.levels[lockLevel]} />
      {inherited ? (
        <span className="inline-flex flex-wrap items-center gap-1 text-xs text-mute">
          {messages.effective}:
          <LockTag level={inherited} label={messages.levels[inherited]} />
          ({messages.inherited})
        </span>
      ) : null}
    </span>
  )
}
