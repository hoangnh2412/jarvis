import { Tag } from '@platform/core'
import { getOrgMessages, type OrgLocale } from '../../localization'
import { ORG_LOCK_LEVEL, type OrgLockLevelValue } from '../../types'

export type OrgLockBadgeProps = {
  /** Mức khoá riêng của org */
  lockLevel: OrgLockLevelValue
  /** Mức khoá thật — khác mức riêng thì hiện thêm mức thật (lan từ tenant / org cha) */
  effectiveLockLevel?: OrgLockLevelValue
  locale?: OrgLocale
  className?: string
}

const LOCK_SEVERITY: Record<OrgLockLevelValue, 'success' | 'warn' | 'danger'> = {
  [ORG_LOCK_LEVEL.none]: 'success',
  [ORG_LOCK_LEVEL.write]: 'warn',
  [ORG_LOCK_LEVEL.readWrite]: 'danger',
}

/** Hiển thị mức khoá riêng; mức thật khác mức riêng thì thêm dòng mức thật (khoá lan từ cha). */
export function OrgLockBadge({
  lockLevel,
  effectiveLockLevel,
  locale = 'vi',
  className = '',
}: OrgLockBadgeProps) {
  const messages = getOrgMessages(locale).lock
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
      <Tag severity={LOCK_SEVERITY[lockLevel]}>{messages.levels[lockLevel]}</Tag>
      {inherited ? (
        <span className="inline-flex flex-wrap items-center gap-1 text-xs text-mute">
          {messages.effective}:
          <Tag severity={LOCK_SEVERITY[inherited]}>{messages.levels[inherited]}</Tag>
          ({messages.inherited})
        </span>
      ) : null}
    </span>
  )
}
