/** Envelope `BaseResponse` của Host: `code` dạng `{EntryAssembly}:{mã}`, `data` khi thành công, `error` khi lỗi. */
export interface JarvisEnvelope<T> {
  code?: string;
  data?: T;
  error?: JarvisError | null;
}

export interface JarvisError {
  message?: string | null;
  systemMessage?: string | null;
}

export interface WhoAmI {
  authenticated: boolean;
  scheme: string | null;
  name: string | null;
}

export interface SettingGroup {
  name?: string;
  displayName?: string;
}

/** Form item trả bởi `GET /settings/form` — definition + giá trị hiện tại hoặc kế thừa. */
export interface SettingFormItem {
  group: string;
  key: string;
  name: string;
  type: string;
  options?: string | null;
  description?: string | null;
  defaultValue?: string | null;
  isReadOnly: boolean;
  isEncrypted: boolean;
  value: string;
  isPersisted: boolean;
  /** Phạm vi mà giá trị kế thừa từ ("Platform" | "Tenant" | null khi là giá trị riêng). */
  inheritedFrom?: string | null;
}

// --- Đăng nhập (ADR realm-scope-lock D2) ---

export interface LoginCredentials {
  userName: string;
  password: string;
}

/** `POST /api/v1/platform/account/login` → `data`. */
export interface PlatformLoginData {
  accessToken: string;
  refreshToken?: string;
  userId?: string;
}

/** `POST /api/v1/app/account/login` → `data`. */
export interface AppLoginData {
  accessToken: string;
  refreshToken?: string;
  userId?: string;
  tenantId: string;
  orgId: string;
}

// --- Catalog Tenant / Org trên Master (D3, D4) ---

/** Trên dây là chuỗi camelCase (D4). */
export type CatalogLockLevel = 'none' | 'write' | 'readWrite';

export interface CatalogLockBody {
  level?: CatalogLockLevel | string;
}

/** `GET /api/v1/platform/tenants` — descriptor đầy đủ (Platform). */
export interface PlatformTenant {
  id: string;
  code: string;
  name: string;
  parentId?: string | null;
  lockLevel: CatalogLockLevel;
  effectiveLockLevel: CatalogLockLevel;
  connectionString?: string | null;
}

/** `GET /api/v1/app/tenants` — DTO App, không có `connectionString` (D3). */
export interface AppTenant {
  id: string;
  code: string;
  name: string;
  parentId?: string | null;
  lockLevel: CatalogLockLevel;
  effectiveLockLevel: CatalogLockLevel;
}

/** `GET /api/v1/platform/orgs`. */
export interface PlatformOrg {
  id: string;
  tenantId: string;
  code: string;
  name: string;
  parentId?: string | null;
  lockLevel: CatalogLockLevel;
  effectiveLockLevel: CatalogLockLevel;
}

/** `GET /api/v1/app/orgs` — DTO App; kèm `tenantId` để phân biệt org của tenant con (D2.1, SubtreeOrgTenantVisibility). */
export interface AppOrg {
  id: string;
  tenantId: string;
  code: string;
  name: string;
  parentId?: string | null;
  lockLevel: CatalogLockLevel;
  effectiveLockLevel: CatalogLockLevel;
}

// --- Tạo Tenant / Org kèm admin ban đầu (D3, DEC-ARC-009) ---

/** `initialAdmin` trong body tạo tenant / org — bắt buộc (98408 / 98308 khi thiếu). */
export interface CatalogAdminAccountInput {
  username: string;
  email: string;
  password: string;
  displayName?: string;
}

/** Body `POST /api/v1/platform/tenants`. */
export interface CreateTenantBody {
  code: string;
  name: string;
  parentId: string | null;
  initialAdmin: CatalogAdminAccountInput;
}

/** Body `POST /api/v1/platform/orgs` — `tenantId` chỉ trong body (D3). */
export interface CreateOrgBody {
  tenantId: string;
  code: string;
  name: string;
  parentId: string | null;
  initialAdmin: CatalogAdminAccountInput;
}

/** Tài khoản admin host đã tạo (`CatalogAdminProvisionResult`). */
export interface CatalogAdminProvisionResult {
  userId: string;
  username: string;
}

/**
 * `POST /platform/tenants` → `data`. Host có `IPlatformCatalogAdminProvisioner`: `{ tenant, initialAdmin }`;
 * không có: descriptor trần (`id`… ở gốc).
 */
export interface CreateTenantData {
  tenant?: PlatformTenant;
  initialAdmin?: CatalogAdminProvisionResult;
  id?: string;
}

/** `POST /platform/orgs` → `data` (tương tự tenant). */
export interface CreateOrgData {
  org?: PlatformOrg;
  initialAdmin?: CatalogAdminProvisionResult;
  id?: string;
}

/** Body `POST /api/v1/app/orgs` — tenant ambient từ JWT (ORG-AC-026), không có `tenantId`. */
export interface CreateOrgAppBody {
  code: string;
  name: string;
  parentId?: string | null;
  initialAdmin: CatalogAdminAccountInput;
}

/** Body `PUT /api/v1/app/orgs/{id}`. */
export interface UpdateOrgAppBody {
  code: string;
  name: string;
}

// --- Catalog API (CAT module) ---

export type {
  EffectiveCatalogGroup,
  EffectiveCatalogItem,
  CreateGroupRequest,
  CreateItemRequest,
} from './catalog-models';

// --- Hồ sơ Org (D5) ---

/** Phần lõi hồ sơ (`OrgProfileContent`) — chỉ khai báo các trường test dùng. */
export interface OrgProfileCore {
  address?: string | null;
  phone?: string | null;
  fax?: string | null;
  email?: string | null;
  website?: string | null;
  representative?: string | null;
  bankAccount?: string | null;
  bankName?: string | null;
  province?: string | null;
  [key: string]: unknown;
}

export interface OrgProfileOrg {
  id: string;
  code: string;
  name: string;
}

/** `GET/PUT /api/v1/app/org-profile` → `data`. `org` chỉ đọc. */
export interface OrgProfile {
  org: OrgProfileOrg;
  core: OrgProfileCore;
  extensions?: Record<string, unknown> | null;
}

/** Body `PUT /api/v1/app/org-profile` — không có `orgId` (chủ hồ sơ = org của phạm vi request). */
export interface OrgProfileSaveBody {
  core: OrgProfileCore;
  extensions?: Record<string, unknown>;
}
