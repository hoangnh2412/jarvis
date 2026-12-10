/** Mã quyền tenant — khớp backend `Platform.Tenant.*` (grants lấy từ `/api/v1/me`). */
export const TENANT_PERMISSIONS = {
  view: 'Platform.Tenant.View',
  create: 'Platform.Tenant.Create',
  update: 'Platform.Tenant.Update',
  /** Đổi mức khoá = quyền `Delete` cũ — tenant không xoá được (ADR realm-scope-lock D3, D4) */
  lock: 'Platform.Tenant.Delete',
  connection: 'Platform.Tenant.Connection',
  manage: 'Platform.Tenant.Manage',
} as const

export type TenantPermissionKey = keyof typeof TENANT_PERMISSIONS
