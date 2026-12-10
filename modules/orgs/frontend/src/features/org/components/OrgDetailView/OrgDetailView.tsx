import type { ReactNode } from 'react'
import type { Org } from '../../types'
import { getOrgMessages, type OrgLocale } from '../../localization'
import { OrgLockBadge } from '../OrgLockBadge'

export type OrgDetailViewProps = {
  org: Org
  locale?: OrgLocale
  /** Nhãn hiển thị cho tenant chủ (vd. `mã — tên`); không truyền thì hiện id. */
  tenantLabel?: string
  /** Nhãn org cha (`mã — tên`); không truyền mà có `parentId` thì hiện id. */
  parentLabel?: string
}

function Row({ label, value }: { label: string; value: ReactNode }) {
  return (
    <div className="grid grid-cols-[140px_1fr] gap-3 border-b border-slate-100 py-3 last:border-b-0">
      <span className="text-sm font-medium text-slate-500">{label}</span>
      <span className="text-sm break-all text-slate-800">{value}</span>
    </div>
  )
}

/** Chi tiết org: mức khoá riêng và mức khoá thật (khác nhau khi khoá lan từ cha). */
export function OrgDetailView({ org, locale = 'vi', tenantLabel, parentLabel }: OrgDetailViewProps) {
  const messages = getOrgMessages(locale)
  return (
    <div className="rounded-xl border border-slate-200 bg-slate-50/40 px-4">
      <Row label={messages.detail.code} value={<code className="font-mono">{org.code}</code>} />
      <Row label={messages.detail.name} value={org.name} />
      <Row
        label={messages.detail.parent}
        value={
          org.parentId
            ? (parentLabel ?? <code className="font-mono">{org.parentId}</code>)
            : messages.detail.parentNone
        }
      />
      <Row
        label={messages.lock.own}
        value={<OrgLockBadge lockLevel={org.lockLevel} locale={locale} />}
      />
      <Row
        label={messages.lock.effective}
        value={(
          <span className="inline-flex flex-wrap items-center gap-2">
            <OrgLockBadge lockLevel={org.effectiveLockLevel} locale={locale} />
            {org.effectiveLockLevel !== org.lockLevel ? (
              <span className="text-xs text-slate-500">({messages.lock.inherited})</span>
            ) : null}
          </span>
        )}
      />
      <Row
        label={messages.detail.tenant}
        value={tenantLabel ?? <code className="font-mono">{org.tenantId}</code>}
      />
    </div>
  )
}
