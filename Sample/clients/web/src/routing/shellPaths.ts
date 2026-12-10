import { DEFAULT_IDENTITY_ROUTES } from '@platform/identity'
import { ORGSTRUCTURE_ROUTES } from '@platform/orgstructure'
import { FILE_MANAGER_ROUTES, IMPORT_ROUTES, PERMISSION_ROUTES, TENANT_ROUTES } from '@platform/core'
import { ORG_ROUTES } from '@platform/orgs'
import { DASHBOARD_ROUTES } from '../features/dashboard/routes/paths'
import { PLANNER_ROUTES } from '../features/planner/routes/paths'
import { DYNAMIC_FORM_ROUTES } from '../features/dynamicForm/routes/paths'
import { CRAFT_DOC_ROUTES } from '../features/craftDoc/routes/paths'
import { TIMESHEET_ROUTES } from '../features/timesheet'
import { IMPORT_EXPORT_ROUTES } from '@platform/importexport'

export const APP_SHELL = '/app'
export const PLATFORM_SHELL = '/platform'

export type ShellId = 'app' | 'platform'

export const SHELL_BASE: Record<ShellId, string> = {
  app: APP_SHELL,
  platform: PLATFORM_SHELL,
}

export function shellPath(shell: ShellId, path: string): string {
  const normalized = path.startsWith('/') ? path : `/${path}`
  if (normalized.startsWith(`${APP_SHELL}/`) || normalized === APP_SHELL) return normalized
  if (normalized.startsWith(`${PLATFORM_SHELL}/`) || normalized === PLATFORM_SHELL) return normalized
  return `${SHELL_BASE[shell]}${normalized}`
}

export function shellFromPathname(pathname: string): ShellId | null {
  if (pathname === APP_SHELL || pathname.startsWith(`${APP_SHELL}/`)) return 'app'
  if (pathname === PLATFORM_SHELL || pathname.startsWith(`${PLATFORM_SHELL}/`)) return 'platform'
  return null
}

export function loginPathForShell(shell: ShellId): string {
  return shell === 'app' ? DEFAULT_IDENTITY_ROUTES.appLogin : DEFAULT_IDENTITY_ROUTES.platformLogin
}

export function loginPathForPathname(pathname: string): string {
  const shell = shellFromPathname(pathname)
  return loginPathForShell(shell ?? 'app')
}

export function shellHomePath(shell: ShellId): string {
  return shell === 'app' ? shellPath('app', DASHBOARD_ROUTES.home) : shellPath('platform', ORG_ROUTES.list)
}

/** Đường dẫn tuyệt đối cho menu Hệ thống theo shell (Master vs Tenant qua header HTTP). */
export function systemRoutes(shell: ShellId) {
  const base = SHELL_BASE[shell]
  return {
    orgStructure: `${base}${ORGSTRUCTURE_ROUTES.orgStructure}`,
    users: `${base}${DEFAULT_IDENTITY_ROUTES.users}`,
    roles: `${base}${DEFAULT_IDENTITY_ROUTES.roles}`,
    policyScopes: `${base}${DEFAULT_IDENTITY_ROUTES.policyScopes}`,
    permissions: `${base}${PERMISSION_ROUTES.list}`,
  }
}

/** Trang Hệ thống chỉ có trên shell App. */
export const appSystemPaths = {
  /** Hồ sơ Org đang làm việc (ADR realm-scope-lock D5) */
  orgProfile: shellPath('app', ORG_ROUTES.profile),
  /** Danh sách Org trong tenant đang làm việc — quản trị tenant tự quản lý (ORG-AC-026..034). */
  orgs: shellPath('app', ORG_ROUTES.list),
} as const

export const appDemoPaths = {
  documents: shellPath('app', '/documents'),
  files: shellPath('app', FILE_MANAGER_ROUTES.list),
  planner: shellPath('app', PLANNER_ROUTES.page),
  dynamicForms: shellPath('app', DYNAMIC_FORM_ROUTES.page),
  craftDoc: shellPath('app', CRAFT_DOC_ROUTES.builder),
  timesheet: shellPath('app', TIMESHEET_ROUTES.page),
  students: shellPath('app', '/students'),
  ieTemplates: shellPath('app', IMPORT_EXPORT_ROUTES.templates),
  onboardingDemo: shellPath('app', '/onboarding-demo'),
  notificationsDemo: shellPath('app', '/notifications-demo'),
  accessDemo: shellPath('app', '/access-demo'),
  importPage: shellPath('app', IMPORT_ROUTES.page),
} as const

export const platformConsolePaths = {
  orgs: shellPath('platform', ORG_ROUTES.list),
  tenants: shellPath('platform', TENANT_ROUTES.list),
  tenantCreate: shellPath('platform', TENANT_ROUTES.create),
} as const

export function settingsPath(shell: ShellId): string {
  return shellPath(shell, '/settings')
}

export function settingsImportExportPath(shell: ShellId): string {
  return shellPath(shell, '/settings/import-export')
}
