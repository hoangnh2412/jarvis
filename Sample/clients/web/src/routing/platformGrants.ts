import { authService } from '@platform/identity'

/**
 * Mã quyền của phiên Platform đang lưu (identity ghi từ `/api/v1/me` khi đăng nhập / làm mới).
 * Đọc theo realm `platform` tường minh — không lấy nhầm phiên App đang mở song song.
 */
export function readPlatformGrants(): string[] {
  const permissions = authService.getStoredSession('platform')?.permissions
  return Array.isArray(permissions)
    ? permissions.filter((code): code is string => typeof code === 'string')
    : []
}
