/**
 * Mức khoá catalog — khớp `CatalogLockLevel` backend (chuỗi camelCase trên dây).
 * ADR 2026-11-19 realm-scope-lock D4: thay `status` / `isActive`.
 */
export const TENANT_LOCK_LEVEL = {
  /** Không khoá — dùng bình thường */
  none: 'none',
  /** Khoá ghi — đăng nhập được, chỉ đọc */
  write: 'write',
  /** Khoá đọc-ghi — không đăng nhập được */
  readWrite: 'readWrite',
} as const

export type TenantLockLevelValue =
  (typeof TENANT_LOCK_LEVEL)[keyof typeof TENANT_LOCK_LEVEL]

export const TENANT_LOCK_LEVEL_LABEL: Record<TenantLockLevelValue, string> = {
  [TENANT_LOCK_LEVEL.none]: 'Không khoá',
  [TENANT_LOCK_LEVEL.write]: 'Chỉ đọc',
  [TENANT_LOCK_LEVEL.readWrite]: 'Không cho đăng nhập',
}

export const TENANT_LOCK_LEVEL_OPTIONS = [
  {
    value: TENANT_LOCK_LEVEL.none,
    label: TENANT_LOCK_LEVEL_LABEL[TENANT_LOCK_LEVEL.none],
  },
  {
    value: TENANT_LOCK_LEVEL.write,
    label: TENANT_LOCK_LEVEL_LABEL[TENANT_LOCK_LEVEL.write],
  },
  {
    value: TENANT_LOCK_LEVEL.readWrite,
    label: TENANT_LOCK_LEVEL_LABEL[TENANT_LOCK_LEVEL.readWrite],
  },
] as const

/** Audit + soft-delete dùng chung (IFullAudited) */
export type AuditedFields = {
  createdAt: string
  createdBy?: string | null
  updatedAt?: string | null
  updatedBy?: string | null
  deletedId: string
  deletedAt?: string | null
  deletedBy?: string | null
}

export type Tenant = AuditedFields & {
  id: string
  code: string
  name: string
  /** Mức khoá của riêng tenant */
  lockLevel: TenantLockLevelValue
  /** Mức khoá thật (chỉ đọc) = mức cao nhất trên chuỗi tenant gốc … tenant */
  effectiveLockLevel: TenantLockLevelValue
  parentId?: string | null
}

/** Tài khoản quản trị bootstrap — body `initialAdmin` của `POST /platform/tenants`. */
export type TenantInitialAdminPayload = {
  username: string
  email: string
  password: string
  displayName?: string | null
}

/** Payload tạo tenant. Sửa dùng `UpdateTenantPayload` — không gửi admin. */
export type CreateTenantPayload = {
  code: string
  name: string
  parentId?: string | null
  initialAdmin: TenantInitialAdminPayload
}

/** Body `PUT /platform/tenants/{id}` — không đổi tenant cha (đổi cha là `PUT …/{id}/parent` riêng). */
export type UpdateTenantPayload = {
  code: string
  name: string
}

/** Body `PATCH /platform/tenants/{id}/lock` */
export type SetTenantLockPayload = {
  level: TenantLockLevelValue
}

/** Query danh sách tenant — khớp Platform PagedListRequest */
export type GetTenantListParams = {
  search?: string
  /** Lọc theo mức khoá riêng — query `?lockLevel=` */
  lockLevel?: TenantLockLevelValue
  parentId?: string | null
  page?: number
  /** Page size — query `?size=` */
  size?: number
  /**
   * JSON nested-array string for FilterParser, e.g.
   * `"[[\"FullName\",\"contains\",\"a\"],\"and\",[\"Code\",\"=\",\"acme\"]]"`
   */
  filter?: string
  /** e.g. `"UpdatedAt:desc"` */
  sort?: string
  /** Comma-separated property names */
  columns?: string
}

export type TenantListResult = {
  items: Tenant[]
  total: number
  page?: number
  size?: number
}

export type TenantSubmitHandler<T> = (data: T) => void | Promise<void>

export type { ActionProps } from './mutation'
