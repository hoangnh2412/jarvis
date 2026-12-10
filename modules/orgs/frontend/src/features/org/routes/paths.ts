export const ORG_ROUTES = {
  list: '/orgs',
  /** Hồ sơ Org đang làm việc — chỉ shell App (ADR realm-scope-lock D5) */
  profile: '/org-profile',
} as const

export type OrgRouteKey = keyof typeof ORG_ROUTES

export function getOrgListPath() {
  return ORG_ROUTES.list
}

export function getOrgProfilePath() {
  return ORG_ROUTES.profile
}
