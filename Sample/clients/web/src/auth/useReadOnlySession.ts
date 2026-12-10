import { isReadOnlySession } from '@platform/identity'
import type { AccessRealm } from './realm'

/**
 * Phiên App đang chỉ đọc (token có `access_mode=readonly`). Host truyền xuống `readOnly` của các page.
 * Đọc thẳng từ token trong localStorage mỗi lần render: token chỉ đổi khi đăng nhập/refresh, kéo theo remount shell.
 */
export function useReadOnlySession(realm: AccessRealm = 'app'): boolean {
  return isReadOnlySession(realm)
}
