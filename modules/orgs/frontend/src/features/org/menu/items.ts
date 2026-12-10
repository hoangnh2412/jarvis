import { ORG_PERMISSIONS } from '../permission'
import { ORG_ROUTES } from '../routes'

export type OrgMenuItem = {
  path: string
  label: string
  /** Không có = mục luôn hiện (trang App chỉ đọc, không cần quyền Platform). */
  permission?: string
}

/** Menu org trong app (theo tenant) — `/app/orgs` chỉ đọc, không gắn quyền Platform. */
export const orgMenuItems: OrgMenuItem[] = [
  {
    path: ORG_ROUTES.list,
    label: 'Organization',
  },
]

/** Menu org trên shell Platform. */
export const platformOrgMenuItems: OrgMenuItem[] = [
  {
    path: ORG_ROUTES.list,
    label: 'Organization',
    permission: ORG_PERMISSIONS.view,
  },
]
