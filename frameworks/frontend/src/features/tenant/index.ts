// Pages
export { TenantListPage } from './pages/TenantList'
export type {
  TenantListPageProps,
  TenantListPageContentContext,
  TenantPendingLock,
} from './pages/TenantList'

export { TenantFormPage } from './pages/TenantForm'
export type {
  TenantFormPageProps,
  TenantFormPageContentContext,
} from './pages/TenantForm'

export { TenantDetailPage } from './pages/TenantDetail'
export type {
  TenantDetailPageProps,
  TenantDetailPageContentContext,
} from './pages/TenantDetail'

// Components
export { TenantPageShell } from './components/TenantPageShell'
export type { TenantPageShellProps } from './components/TenantPageShell'

export { TenantForm } from './components/TenantForm'
export type { TenantFormProps, TenantParentOption } from './components/TenantForm'

export { TenantTable } from './components/TenantTable'
export type { TenantTableProps } from './components/TenantTable'

export { TenantLockBadge } from './components/TenantLockBadge'
export type { TenantLockBadgeProps } from './components/TenantLockBadge'

export { FieldSelect } from './components/FieldSelect'
export type {
  FieldSelectOption,
  FieldSelectProps,
} from './components/FieldSelect'

// Types
export {
  TENANT_LOCK_LEVEL,
  TENANT_LOCK_LEVEL_LABEL,
  TENANT_LOCK_LEVEL_OPTIONS,
} from './types'
export type {
  TenantLockLevelValue,
  AuditedFields,
  Tenant,
  CreateTenantPayload,
  TenantInitialAdminPayload,
  UpdateTenantPayload,
  SetTenantLockPayload,
  GetTenantListParams,
  TenantListResult,
  TenantSubmitHandler,
  ActionProps,
} from './types'

// Services (axios API)
export {
  tenantHttp,
  configureTenantHttp,
  callGetTenantList,
  callGetTenant,
  callCreateTenant,
  callUpdateTenant,
  callSetTenantLock,
} from './services'

// Validation
export {
  tenantFormSchema,
  tenantEditFormSchema,
  tenantFormDefaultValues,
} from './validation'
export type { TenantFormData } from './validation'

// Hooks
export { useTenantForm } from './hooks'
export type { UseTenantFormOptions } from './hooks'

// Routes
export {
  TENANT_ROUTES,
  getTenantRouteList,
  getTenantListPath,
  getTenantCreatePath,
  getTenantDetailPath,
  getTenantEditPath,
  configureTenantNavigate,
  navigateTenant,
  tenantPaths,
} from './routes'
export type {
  TenantRouteKey,
  TenantRouteItem,
  TenantNavigateFn,
} from './routes'

// Permission
export { TENANT_PERMISSIONS, hasTenantPermission } from './permission'
export type { TenantPermissionKey } from './permission'

// Menu
export { tenantMenuItems } from './menu'
export type { TenantMenuItem } from './menu'

// Localization
export { tenantMessages, getTenantMessages } from './localization'
export type { TenantLocale } from './localization'

// Constants
export {
  TENANT_ROUTES as TENANT_ROUTE_PATHS,
  BASE_URL_TENANT,
} from './constants'

export { getTenantListMock } from './mocks'

// Theme
export { defaultTenantTheme } from './theme'
export type { TenantTheme } from './theme'

// Content slot helpers
export { resolveTenantContent } from './utils'
export type { TenantSlotContent } from './utils'
