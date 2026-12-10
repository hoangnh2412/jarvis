import { useMemo, useState } from 'react'
import { Outlet, useNavigate } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { AdminLayout, type AdminNavItem } from '@platform/core'
import { authService } from '@platform/identity'
import {
  clearAccessToken,
  clearLoginScope,
  getLoginOrgId,
  getLoginTenantId,
  useReadOnlySession,
  WorkingScopeSelects,
} from '../auth'
import { buildAppMainNav, buildPlatformMainNav, buildShellSecondaryNav } from './buildShellNav'
import { loginPathForShell, shellHomePath, shellPath, type ShellId } from './shellPaths'
import { DYNAMIC_FORM_ROUTES } from '../features/dynamicForm/routes/paths'
import { PLANNER_ROUTES } from '../features/planner/routes/paths'
import { CRAFT_DOC_ROUTES } from '../features/craftDoc/routes/paths'
import { TIMESHEET_ROUTES } from '../features/timesheet'
import { ORGSTRUCTURE_ROUTES } from '@platform/orgstructure'

type ShellAdminLayoutProps = {
  shell: ShellId
}

export function ShellAdminLayout({ shell }: ShellAdminLayoutProps) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [scopeKey, setScopeKey] = useState(
    () => `${getLoginTenantId() ?? ''}:${getLoginOrgId() ?? ''}`,
  )
  // Chỉ shell App có khoá ghi theo tenant/org; hook trả false cho Platform.
  const readOnly = useReadOnlySession(shell)

  const mainNav = useMemo(
    () => (shell === 'app' ? buildAppMainNav() : buildPlatformMainNav()),
    [shell],
  )
  const secondaryNav = useMemo(() => buildShellSecondaryNav(shell), [shell])

  const fillPaths = useMemo(
  () =>
    shell === 'app'
      ? [
          shellPath('app', TIMESHEET_ROUTES.page),
          shellPath('app', PLANNER_ROUTES.page),
          shellPath('app', DYNAMIC_FORM_ROUTES.page),
          shellPath('app', CRAFT_DOC_ROUTES.builder),
          shellPath('app', ORGSTRUCTURE_ROUTES.orgStructure),
        ]
      : [],
    [shell],
  )

  return (
    <AdminLayout
      mainNav={mainNav}
      secondaryNav={secondaryNav}
      fillPaths={fillPaths}
      contentKey={scopeKey}
      scopeSlot={
        shell === 'app' ? (
          <WorkingScopeSelects
            onChange={() =>
              setScopeKey(`${getLoginTenantId() ?? ""}:${getLoginOrgId() ?? ""}`)
            }
          />
        ) : null
      }
      onLogout={async () => {
        // Chỉ đăng xuất realm của shell này; phiên realm kia giữ nguyên (ADR realm-scope-lock D8).
        clearAccessToken(shell);
        clearLoginScope(shell);
        authService.logout(shell);
        // Cache React Query thuộc phiên vừa đăng xuất — không để lại cho lần đăng nhập sau.
        queryClient.clear();
        navigate(loginPathForShell(shell), { replace: true });
        return false;
      }}
    >
      {shell === 'app' && readOnly ? (
        <div
          role="status"
          className="mb-3 shrink-0 rounded-xl border border-amber-200 bg-amber-50 px-4 py-2.5 text-sm text-amber-900"
        >
          <span className="font-semibold">Phiên chỉ đọc</span>
          {' — tenant hoặc tổ chức đang bị khoá ghi. Bạn chỉ xem được dữ liệu.'}
        </div>
      ) : null}
      <Outlet />
    </AdminLayout>
  )
}

export function appNavItems(): AdminNavItem[] {
  return buildAppMainNav()
}

export function platformNavItems(): AdminNavItem[] {
  return buildPlatformMainNav()
}

export { shellHomePath }
