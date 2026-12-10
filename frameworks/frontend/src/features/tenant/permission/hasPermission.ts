/** `*` hoặc `System.All` trong grants = có mọi quyền (khớp `hasPermission` của identity). */
export function hasTenantPermission(
  permissions: readonly string[],
  key: string,
): boolean {
  return (
    permissions.includes('*') ||
    permissions.includes('System.All') ||
    permissions.includes(key)
  )
}
