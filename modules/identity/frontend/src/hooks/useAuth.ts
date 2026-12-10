import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { getIdentityRealm, type IdentityRealm } from '../config'
import {
  authService,
  hasPermission,
  type AuthSession,
  type CurrentUser,
  type LoginPayload,
  type TenantCompany,
} from '../session'

export const AUTH_QUERY_KEYS = {
  CURRENT_USER: ['auth', 'currentUser'] as const,
  COMPANY: ['auth', 'company'] as const,
  PERMISSIONS: ['auth', 'permissions'] as const,
  SESSION: ['auth', 'session'] as const,
}

/** Khóa query của một realm — App và Platform không dùng chung cache phiên. Lọc theo tiền tố `AUTH_QUERY_KEYS.*` vẫn khớp cả hai. */
function realmQueryKey(key: readonly string[], realm: IdentityRealm) {
  return [...key, realm] as const
}

export function useLogin() {
  const queryClient = useQueryClient()

  // Lỗi là body backend (+ status) do platformHttp chuẩn hoá — hiển thị qua getErrorMessage.
  return useMutation<AuthSession, unknown, LoginPayload>({
    mutationFn: (payload: LoginPayload) => authService.executeLogin(payload),
    onSuccess: (session, payload) => {
      const realm: IdentityRealm = payload.realm ?? 'app'
      queryClient.setQueryData(realmQueryKey(AUTH_QUERY_KEYS.SESSION, realm), session)
      queryClient.setQueryData(realmQueryKey(AUTH_QUERY_KEYS.CURRENT_USER, realm), session.user)
      queryClient.setQueryData(realmQueryKey(AUTH_QUERY_KEYS.COMPANY, realm), session.company)
      queryClient.setQueryData(realmQueryKey(AUTH_QUERY_KEYS.PERMISSIONS, realm), session.permissions)
    },
  })
}

/** Làm mới snapshot từ `/api/v1/me` khi mount hoặc focus sau thời hạn tươi 60 giây. */
export function useCurrentUser() {
  const realm = getIdentityRealm()
  return useQuery<CurrentUser>({
    queryKey: realmQueryKey(AUTH_QUERY_KEYS.CURRENT_USER, realm),
    queryFn: () => authService.getCurrentUser(),
    enabled: Boolean(authService.getAccessToken(realm)),
    initialData: () => authService.getStoredSession(realm)?.user as CurrentUser | undefined,
    initialDataUpdatedAt: () => (authService.getStoredSession(realm) ? 0 : undefined),
    staleTime: 60 * 1000,
  })
}

/**
 * Dùng permission snapshot từ `/api/v1/me` cho trạng thái UI; API vẫn phải enforce quyền ở server.
 */
export function useHasPermission(code: string): boolean {
  const currentUserQuery = useCurrentUser()
  const permissionCodes = Object.entries(currentUserQuery.data?.permissions ?? {})
    .filter(([, granted]) => granted)
    .map(([permissionCode]) => permissionCode)

  return hasPermission(permissionCodes, code)
}

export function useTenantCompany() {
  const realm = getIdentityRealm()
  return useQuery<TenantCompany>({
    queryKey: realmQueryKey(AUTH_QUERY_KEYS.COMPANY, realm),
    queryFn: () => authService.getTenantCompany(),
    initialData: () => authService.getStoredSession(realm)?.company as TenantCompany | undefined,
    staleTime: 10 * 60 * 1000,
  })
}

/** Đăng xuất realm của trang đang mở; phiên realm kia giữ nguyên. */
export function useLogout() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      authService.logout()
    },
    onSuccess: () => {
      queryClient.clear()
    },
  })
}
