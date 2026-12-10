import type { ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Navigate } from 'react-router-dom'
import { Loading, getErrorMessage } from '@platform/core'
import { getIdentityConfig, getIdentityRealm } from '../config'
import { useCurrentUser } from '../hooks/useAuth'
import { DEFAULT_IDENTITY_ROUTES } from '../routes'
import { authService, hasPermission, SHELL_ACCESS } from '../session'

export type RequireAuthProps = {
  children: ReactNode
  loginTo?: string
  /** Nội dung khi thiếu quyền truy cập shell; host tự render trang lỗi theo theme. */
  renderForbidden?: () => ReactNode
  /** Nội dung khi không nối được phiên với API. */
  renderSessionError?: () => ReactNode
}

/**
 * Giữ cổng xác thực của SPA ở mức shell; API vẫn phải tự kiểm tra quyền vì client chạy trên máy người dùng.
 */
export function RequireAuth({ children, loginTo, renderForbidden, renderSessionError }: RequireAuthProps) {
  // Chỉ xét phiên của realm trang đang mở; phiên realm kia không tính.
  const realm = getIdentityRealm()
  const token = authService.getAccessToken(realm)
  const session = authService.getStoredSession(realm)
  const currentUserQuery = useCurrentUser()
  // Tenant đang làm việc chỉ có ở phiên App; phiên Platform không có phạm vi tenant (ADR realm-scope-lock D2).
  const alignTenant = realm === 'app'
  const platformTenantQuery = useQuery({
    queryKey: ['auth', 'platform-tenant', realm],
    queryFn: () => authService.alignPlatformTenant(),
    enabled: alignTenant && Boolean(token && session?.isAuthenticated),
    staleTime: 60_000,
  })
  if (!token || !session?.isAuthenticated) {
    const realmLoginPath = realm === 'platform' ? DEFAULT_IDENTITY_ROUTES.platformLogin : getIdentityConfig().loginPath
    return <Navigate to={loginTo ?? realmLoginPath} replace />
  }

  if (alignTenant && platformTenantQuery.isPending) {
    return <Loading label="Đang đồng bộ phiên làm việc..." fullScreen size="lg" />
  }

  if (alignTenant && platformTenantQuery.isError) {
    return renderSessionError ? (
      <>{renderSessionError()}</>
    ) : (
      <div className="p-6 text-sm text-red-600" role="alert">
        <p className="m-0">{getErrorMessage(platformTenantQuery.error, 'Không nối được phiên làm việc với API.')}</p>
        <p className="mb-0 mt-1">Đăng xuất rồi đăng nhập lại.</p>
      </div>
    )
  }

  const codes = Object.entries(currentUserQuery.data?.permissions ?? {})
    .filter(([, granted]) => granted)
    .map(([permission]) => permission)
  if (!hasPermission(codes, SHELL_ACCESS)) {
    if (currentUserQuery.isFetching) {
      return <p className="p-6 text-sm" role="status">Đang kiểm tra quyền truy cập ứng dụng.</p>
    }
    return renderForbidden ? (
      <>{renderForbidden()}</>
    ) : (
      <p className="p-6 text-sm text-red-600" role="alert">
        Quyền truy cập bị từ chối.
      </p>
    )
  }

  return <>{children}</>
}

/**
 * Chặn route được map rõ với catalog hiện tại; route chưa map tiếp tục theo quyết định phạm vi đã chốt.
 */
export function RequirePermission({
  children,
  code,
  renderForbidden,
}: {
  children: ReactNode
  code: string | readonly string[]
  renderForbidden?: () => ReactNode
}) {
  const currentUserQuery = useCurrentUser()
  const codes = Object.entries(currentUserQuery.data?.permissions ?? {})
    .filter(([, granted]) => granted)
    .map(([permission]) => permission)
  const requiredCodes: readonly string[] = typeof code === 'string' ? [code] : code

  if (!requiredCodes.some((requiredCode) => hasPermission(codes, requiredCode))) {
    if (currentUserQuery.isFetching) {
      return <p className="p-6 text-sm" role="status">Đang kiểm tra quyền truy cập chức năng.</p>
    }
    return renderForbidden ? (
      <>{renderForbidden()}</>
    ) : (
      <p className="p-6 text-sm text-red-600" role="alert">
        Quyền truy cập bị từ chối.
      </p>
    )
  }

  return <>{children}</>
}
