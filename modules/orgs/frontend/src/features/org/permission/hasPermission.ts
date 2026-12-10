import type { OrgPermissionKey } from './keys'

/** `*` hoặc `System.All` trong grants = có mọi quyền (khớp `hasPermission` của identity). */
export function hasOrgPermission(
  permissions: readonly string[],
  key: OrgPermissionKey,
): boolean {
  return (
    permissions.includes('*') ||
    permissions.includes('System.All') ||
    permissions.includes(key)
  )
}
