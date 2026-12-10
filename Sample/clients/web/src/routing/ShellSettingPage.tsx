import { SettingPage, configureSettingConnection } from '@platform/setting'
import { decodeAccessTokenClaims } from '@platform/identity'
import { BASE_URL } from '../constants'
import { getAccessToken } from '../auth/accessToken'
import { getApiScopeHeaders } from '../auth/apiScope'
import { getLoginTenantId, getLoginOrgId } from '../auth/loginScope'
import type { ShellId } from './shellPaths'

type ShellSettingPageProps = {
  shell: ShellId
  /** Khi truyền orgId, cài đặt được lưu riêng cho Org (SET-UC-005). */
  orgId?: string
}

const ADMIN_ROLES = ['Admin', 'TenantAdmin', 'OrgAdmin']
const ROLE_CLAIM = 'http://schemas.microsoft.com/ws/2008/06/identity/claims/role'

/** Kiểm user hiện tại có phải admin không (SET-BR-007: admin được sửa mục chỉ đọc). */
function detectIsAdmin(shell: ShellId): boolean {
  const claims = decodeAccessTokenClaims(getAccessToken(shell))
  if (!claims) return false
  const roles = claims[ROLE_CLAIM]
  if (!roles) return false
  const roleList = Array.isArray(roles) ? roles : [roles]
  return roleList.some((role) => ADMIN_ROLES.includes(String(role)))
}

/** Header mỗi request: Bearer của phiên đúng site + header phạm vi (App). Không gửi API key — API theo vùng chỉ nhận phiên đăng nhập. */
function settingHeaders(shell: ShellId): Record<string, string> {
  const token = getAccessToken(shell)
  return {
    ...(shell === 'app' ? getApiScopeHeaders() : {}),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  }
}

function resolveSettingApiBase(shell: ShellId, orgId?: string): string {
  const apiRoot = String(BASE_URL ?? '/api/').replace(/\/+$/, '')
  if (shell === 'platform') return `${apiRoot}/v1/platform/settings`
  if (orgId) return `${apiRoot}/v1/org/settings`
  return `${apiRoot}/v1/settings`
}

function configureShellSetting(shell: ShellId, orgId?: string) {
  configureSettingConnection({
    apiBase: resolveSettingApiBase(shell, orgId),
    tenantId: shell === 'app' ? (getLoginTenantId() ?? '') : '',
    apiKey: '',
    headers: () => settingHeaders(shell),
    requiresTenant: shell === 'app',
    orgId: orgId ?? (shell === 'app' ? (getLoginOrgId() ?? '') : ''),
    isAdmin: detectIsAdmin(shell),
  })
}

/**
 * App (tenant) → `/api/v1/settings` của tenant đang làm việc.
 * App (org) → `/api/v1/org/settings` với X-Org-Id — cài đặt riêng Org (SET-UC-005).
 * Platform → `/api/v1/platform/settings`, không thuộc tenant (ADR 2026-11-19 D6).
 * Cấu hình ngay khi render (idempotent) vì SettingPage nạp dữ liệu trong effect của chính nó — effect con chạy trước cha.
 * `key` buộc nạp lại khi chuyển site/org trong SPA.
 */
export function ShellSettingPage({ shell, orgId }: ShellSettingPageProps) {
  configureShellSetting(shell, orgId)
  return <SettingPage key={`${shell}:${orgId ?? ''}`} />
}
