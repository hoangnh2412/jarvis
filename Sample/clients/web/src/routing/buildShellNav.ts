import { Boxes, FlaskConical, LayoutDashboard, Network, Settings, HelpCircle } from 'lucide-react'
import type { AdminNavItem } from '@platform/core'
import { DASHBOARD_ROUTES } from '../features/dashboard/routes/paths'
import {
  appDemoPaths,
  appSystemPaths,
  platformConsolePaths,
  settingsPath,
  shellPath,
  systemRoutes,
  type ShellId,
} from './shellPaths'

export function buildAppMainNav(): AdminNavItem[] {
  const system = systemRoutes('app')
  return [
    {
      id: 'dashboard',
      label: 'Tổng quan',
      icon: LayoutDashboard,
      path: shellPath('app', DASHBOARD_ROUTES.home),
    },
    {
      id: 'demo',
      label: 'Demo',
      icon: FlaskConical,
      path: shellPath('app', '/demo'),
      children: [
        { id: 'documents', label: 'Tài liệu', path: appDemoPaths.documents },
        { id: 'files', label: 'Files', path: appDemoPaths.files },
        { id: 'planner', label: 'Planner', path: appDemoPaths.planner },
        { id: 'dynamic-forms', label: 'Form', path: appDemoPaths.dynamicForms },
        { id: 'craft-doc', label: 'Craft DOCX', path: appDemoPaths.craftDoc },
        { id: 'timesheet', label: 'Timesheet', path: appDemoPaths.timesheet },
        { id: 'students', label: 'Học sinh', path: appDemoPaths.students },
        { id: 'ie-templates', label: 'Excel templates', path: appDemoPaths.ieTemplates },
        { id: 'onboarding-demo', label: 'Onboarding Demo', path: appDemoPaths.onboardingDemo },
        { id: 'notifications-demo', label: 'Notification Demo', path: appDemoPaths.notificationsDemo },
        { id: 'access-demo', label: 'Access Demo', path: appDemoPaths.accessDemo },
      ],
    },
    {
      id: 'system',
      label: 'Hệ thống',
      icon: Network,
      path: shellPath('app', '/system'),
      children: [
        { id: 'orgs', label: 'Organization', path: appSystemPaths.orgs },
        { id: 'org-structure', label: 'Cơ cấu tổ chức', path: system.orgStructure },
        { id: 'org-profile', label: 'Hồ sơ tổ chức', path: appSystemPaths.orgProfile },
        { id: 'identity-users', label: 'Người dùng', path: system.users },
        { id: 'identity-roles', label: 'Vai trò', path: system.roles },
        { id: 'permissions', label: 'Permission', path: system.permissions },
        { id: 'policy-scopes', label: 'Phạm vi truy cập', path: system.policyScopes },
      ],
    },
  ]
}

export function buildPlatformMainNav(): AdminNavItem[] {
  const system = systemRoutes('platform')
  return [
    {
      id: 'platform',
      label: 'Platform',
      icon: Boxes,
      path: shellPath('platform', '/console'),
      children: [
        { id: 'orgs', label: 'Organization', path: platformConsolePaths.orgs },
        { id: 'tenants', label: 'Tenant', path: platformConsolePaths.tenants },
      ],
    },
    {
      id: 'system',
      label: 'Hệ thống',
      icon: Network,
      path: shellPath('platform', '/system'),
      children: [
        { id: 'identity-users', label: 'Người dùng', path: system.users },
        { id: 'identity-roles', label: 'Vai trò', path: system.roles },
        { id: 'permissions', label: 'Permission', path: system.permissions },
        { id: 'policy-scopes', label: 'Phạm vi truy cập', path: system.policyScopes },
      ],
    },
  ]
}

export function buildShellSecondaryNav(shell: ShellId): AdminNavItem[] {
  return [
    { id: 'settings', label: 'Cài đặt', icon: Settings, path: settingsPath(shell) },
    { id: 'help', label: 'Trợ giúp', icon: HelpCircle, path: shellPath(shell, '/help') },
  ]
}
