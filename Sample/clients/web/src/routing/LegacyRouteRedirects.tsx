import { Navigate, useLocation } from 'react-router-dom'
import { shellFromPathname, shellPath } from './shellPaths'

const LEGACY_PREFIXES = [
  '/dashboard',
  '/documents',
  '/files',
  '/planner',
  '/dynamic-forms',
  '/craft-doc',
  '/timesheet',
  '/students',
  '/onboarding-demo',
  '/notifications-demo',
  '/access-demo',
  '/craft-pdf',
  '/import-export',
  '/settings',
  '/help',
  '/system',
  '/permissions',
  '/orgs',
  '/tenants',
  '/users',
  '/roles',
  '/profile',
] as const

function shouldLegacyRedirect(pathname: string): boolean {
  if (shellFromPathname(pathname)) return false
  if (pathname === '/' || pathname === '') return false
  return LEGACY_PREFIXES.some(
    (prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`),
  )
}

/** Chuyển URL cũ (không có shell) sang `/app/...` — giữ bookmark tạm thời. */
export function LegacyRouteRedirects() {
  const { pathname, search, hash } = useLocation()
  if (!shouldLegacyRedirect(pathname)) return null
  const target = shellPath('app', `${pathname}${search}${hash}`)
  return <Navigate to={target} replace />
}
