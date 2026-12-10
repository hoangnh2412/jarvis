import { Navigate, Route } from 'react-router-dom'
import {
  AccountProfilePage,
  ChangePasswordPage,
  ImportPage,
  IMPORT_ROUTES,
  PermissionCatalogPage,
  PERMISSION_ROUTES,
  TenantDetailPage,
  TenantFormPage,
  TenantListPage,
} from '@platform/core'
import { FilesPage, FILE_MANAGER_ROUTES } from '@platform/files'
import { PlatformUsersPage, PolicyScopesPage, RolesPage, UsersPage } from '@platform/identity'
import { OrgListPage, ORG_ROUTES } from '@platform/orgs'
import { OrgProfilePage } from '@platform/businessprofile'
import { NumberingTemplatePage, NumberingHistoryPage } from '@platform/numbering'
import { ORGSTRUCTURE_ROUTES, OrgStructurePage } from '@platform/orgstructure'
import { useReadOnlySession } from '../auth'
import {
  IMPORT_EXPORT_ROUTES,
  TemplateConfigurationPage,
  TemplateFormPage,
  TemplateListPage,
  TemplateMetadataPage,
} from '@platform/importexport'
import { DASHBOARD_ROUTES } from '../features/dashboard/routes/paths'
import { DYNAMIC_FORM_DEMO_ID, DYNAMIC_FORM_ROUTES, DynamicFormBuilderPage } from '../features/dynamicForm'
import { CRAFT_DOC_ROUTES } from '../features/craftDoc/routes/paths'
import { CraftDocBuilderPage } from '../features/craftDoc'
import { PLANNER_ROUTES } from '../features/planner/routes/paths'
import { PlannerPage } from '../features/planner'
import { TIMESHEET_ROUTES, TimesheetPage } from '../features/timesheet'
import { AccessDemoPage } from '../pages/AccessDemoPage'
import { OnboardingDemoPage } from '../pages/OnboardingDemoPage'
import { ImportExportSettingPage } from '../pages/ImportExportSettingPage'
import { StudentFormPage } from '../pages/StudentFormPage'
import { StudentImportPage } from '../pages/StudentImportPage'
import { StudentListPage } from '../pages/StudentListPage'
import { ShellSettingPage } from './ShellSettingPage'
import { readPlatformGrants } from './platformGrants'
import { DashboardPage } from '../features/dashboard'
import type { ReactNode } from 'react'
import { useParams } from 'react-router-dom'
import type { ShellId } from './shellPaths'

function stripLeadingSlash(path: string) {
  return path.replace(/^\//, '')
}

function PlaceholderPage({ title }: { title: string }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <h2 className="m-0 text-lg font-semibold text-slate-900">{title}</h2>
      <p className="mt-2 m-0 text-sm text-slate-500">
        Trang placeholder — thay bằng page module của app.
      </p>
    </div>
  )
}

function TenantDetailRoute() {
  const { id = '' } = useParams()
  return <TenantDetailPage tenantId={id} grants={readPlatformGrants()} />
}

// Grants đọc trong component route (mỗi lần mount), không đọc lúc App render — đăng nhập/đăng xuất Platform
// không reload trang nên đọc một lần ở `renderPlatformShellRoutes` sẽ giữ grants cũ.
function TenantListRoute() {
  return <TenantListPage withQueryBuilder={false} grants={readPlatformGrants()} />
}

function OrgListRoute() {
  return <OrgListPage locale="vi" platformCatalog grants={readPlatformGrants()} />
}

/**
 * ORG-AC-026..034: quản trị tenant tự tạo/sửa/khoá Org trong nhánh tenant đang làm việc.
 * `canManage` không kèm `grants` — demo mở quyền ghi cho mọi user App (Sample không có mã quyền
 * `Platform.Org.*` ở site App; host thật nên gắn `grants` đọc từ `/api/v1/me` giống `TenantListRoute`).
 */
function AppOrgListRoute() {
  return <OrgListPage locale="vi" canManage />
}

function TenantEditRoute() {
  const { id = '' } = useParams()
  return <TenantFormPage mode="edit" tenantId={id} />
}

function DynamicFormBuilderRoute() {
  return <DynamicFormBuilderPage formId={DYNAMIC_FORM_DEMO_ID} locale="vi" />
}

function ImportExportTemplateEditRoute() {
  const { code = '' } = useParams()
  return <TemplateMetadataPage code={decodeURIComponent(code)} />
}

function ImportExportTemplateConfigurationRoute() {
  const { code = '' } = useParams()
  return <TemplateConfigurationPage code={decodeURIComponent(code)} />
}

/**
 * Phải là Fragment chứa `<Route>` — không bọc trong custom component (React Router v6).
 * Cơ cấu tổ chức chỉ thuộc App; người dùng Platform dùng trang + API `/platform/users` (ADR 2026-11-19 D1, D8).
 */
/** Phiên App khoá ghi (claim access_mode=readonly): cơ cấu tổ chức chỉ xem (ADR realm-scope-lock D4). */
function OrgStructureRoute() {
  const readOnly = useReadOnlySession('app')
  return <OrgStructurePage readOnly={readOnly} />
}

/** Hồ sơ Org đang làm việc — chỉ xem khi phiên khoá ghi. */
function OrgProfileRoute() {
  const readOnly = useReadOnlySession('app')
  return <OrgProfilePage locale="vi" readOnly={readOnly} />
}

function systemManagementRouteElements(shell: ShellId) {
  const orgStructurePath = stripLeadingSlash(ORGSTRUCTURE_ROUTES.orgStructure)
  return (
    <>
      {shell === 'app' ? <Route path={orgStructurePath} element={<OrgStructureRoute />} /> : null}
      <Route
        path={stripLeadingSlash('/system/users')}
        element={shell === 'app' ? <UsersPage /> : <PlatformUsersPage />}
      />
      <Route path={stripLeadingSlash('/system/roles')} element={<RolesPage />} />
      <Route path={stripLeadingSlash('/system/policy-scopes')} element={<PolicyScopesPage />} />
      <Route path={stripLeadingSlash(PERMISSION_ROUTES.list)} element={<PermissionCatalogPage locale="vi" />} />
      <Route path="settings" element={<ShellSettingPage shell={shell} />} />
      {/* Import/export là API App (ADR realm-scope-lock 5.1) — không mount trên shell Platform. */}
      {shell === 'app' ? <Route path="settings/import-export" element={<ImportExportSettingPage />} /> : null}
      <Route path="help" element={<PlaceholderPage title="Trợ giúp" />} />
      <Route path="profile" element={<AccountProfilePage />} />
      <Route path="change-password" element={<ChangePasswordPage />} />
    </>
  )
}

export function renderAppShellRoutes(notificationDemo: ReactNode) {
  return (
    <>
      <Route index element={<Navigate to={stripLeadingSlash(DASHBOARD_ROUTES.home)} replace />} />
      <Route path={stripLeadingSlash(DASHBOARD_ROUTES.home)} element={<DashboardPage />} />
      <Route path="onboarding-demo" element={<OnboardingDemoPage />} />
      <Route path="notifications-demo" element={notificationDemo} />
      <Route path="access-demo" element={<AccessDemoPage />} />
      <Route path="documents" element={<PlaceholderPage title="Tài liệu" />} />
      <Route path={stripLeadingSlash(FILE_MANAGER_ROUTES.list)} element={<FilesPage locale="vi" />} />
      <Route path={stripLeadingSlash(PLANNER_ROUTES.page)} element={<PlannerPage locale="vi" />} />
      <Route path={stripLeadingSlash(TIMESHEET_ROUTES.page)} element={<TimesheetPage locale="vi" />} />
      <Route path={stripLeadingSlash(DYNAMIC_FORM_ROUTES.page)} element={<DynamicFormBuilderRoute />} />
      <Route path={stripLeadingSlash(CRAFT_DOC_ROUTES.builder)} element={<CraftDocBuilderPage locale="vi" />} />
      <Route path={stripLeadingSlash(IMPORT_ROUTES.page)} element={<ImportPage locale="vi" />} />
      <Route path={stripLeadingSlash(IMPORT_EXPORT_ROUTES.templates)} element={<TemplateListPage />} />
      <Route path={stripLeadingSlash(IMPORT_EXPORT_ROUTES.templateCreate)} element={<TemplateFormPage />} />
      <Route path={stripLeadingSlash(IMPORT_EXPORT_ROUTES.templateEdit)} element={<ImportExportTemplateEditRoute />} />
      <Route
        path={stripLeadingSlash(IMPORT_EXPORT_ROUTES.templateConfiguration)}
        element={<ImportExportTemplateConfigurationRoute />}
      />
      <Route path="students" element={<StudentListPage />} />
      <Route path="students/import" element={<StudentImportPage />} />
      <Route path="students/create" element={<StudentFormPage mode="create" />} />
      <Route path="students/:id/edit" element={<StudentFormPage mode="edit" />} />
      {/* Numbering — quản lý mẫu số + lịch sử */}
      <Route path="numbering/templates" element={<NumberingTemplatePage />} />
      <Route path="numbering/history" element={<NumberingHistoryPage />} />
      {/* Hồ sơ Org đang làm việc — chỉ App, không có ở Platform (ADR realm-scope-lock D5). */}
      <Route path={stripLeadingSlash(ORG_ROUTES.profile)} element={<OrgProfileRoute />} />
      {/* Danh sách Org tự quản trị trong nhánh tenant — ORG-AC-026..034 (D3). */}
      <Route path={stripLeadingSlash(ORG_ROUTES.list)} element={<AppOrgListRoute />} />
      {systemManagementRouteElements('app')}
      <Route path="*" element={<Navigate to={stripLeadingSlash(DASHBOARD_ROUTES.home)} replace />} />
    </>
  )
}

export function renderPlatformShellRoutes() {
  const orgListPath = stripLeadingSlash(ORG_ROUTES.list)
  const tenantListPath = stripLeadingSlash('/tenants')
  return (
    <>
      <Route index element={<Navigate to={orgListPath} replace />} />
      <Route path={orgListPath} element={<OrgListRoute />} />
      {/* Query builder nạp trường lọc qua API App — tắt trên shell Platform. */}
      <Route path={tenantListPath} element={<TenantListRoute />} />
      <Route path={`${tenantListPath}/create`} element={<TenantFormPage mode="create" />} />
      <Route path={`${tenantListPath}/:id`} element={<TenantDetailRoute />} />
      <Route path={`${tenantListPath}/:id/edit`} element={<TenantEditRoute />} />
      {systemManagementRouteElements('platform')}
      <Route path="*" element={<Navigate to={orgListPath} replace />} />
    </>
  )
}
