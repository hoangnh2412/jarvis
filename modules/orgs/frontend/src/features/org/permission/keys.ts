/**
 * Mã quyền org — khớp backend `Platform.Org.*` (grants lấy từ `/api/v1/me`).
 * Trang App (`/app/orgs`, hồ sơ org) chỉ đọc, không cần quyền Platform.
 */
export const ORG_PERMISSIONS = {
  view: 'Platform.Org.View',
  create: 'Platform.Org.Create',
  update: 'Platform.Org.Update',
  /** Đổi mức khoá = quyền `Delete` — org không xoá được (ADR realm-scope-lock D3, D4) */
  lock: 'Platform.Org.Delete',
  manage: 'Platform.Org.Manage',
} as const

/** Alias giữ import cũ — cùng một bộ mã. */
export const PLATFORM_ORG_CATALOG_PERMISSIONS = ORG_PERMISSIONS

export type OrgPermissionKey =
  (typeof ORG_PERMISSIONS)[keyof typeof ORG_PERMISSIONS]
