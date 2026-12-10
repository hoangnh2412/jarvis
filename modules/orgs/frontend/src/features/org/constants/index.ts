export const ORG_TENANT_HEADER = 'X-Tenant-Id'

export const ORG_ID_HEADER = 'X-Org-Id'

/**
 * Tenant demo trùng Sample.
 * @deprecated Không còn dùng làm tenant mặc định — tenant phải chọn / tiêm tường minh (ADR realm-scope-lock D2, D3).
 */
export const ORG_DEFAULT_TENANT_ID = '00000000-0000-0000-0000-000000000001'

/** CRUD + khoá catalog trên shell Platform. */
export const ORG_PLATFORM_API_PATH = 'v1/platform/orgs'

/** Chỉ đọc trên shell App (ambient tenant/org). */
export const ORG_APP_API_PATH = 'v1/app/orgs'

/** Hồ sơ của Org đang làm việc trên shell App — chỉ GET / PUT (ADR realm-scope-lock D5). */
export const ORG_PROFILE_API_PATH = 'v1/app/org-profile'

/** @deprecated Dùng {@link ORG_PLATFORM_API_PATH} hoặc {@link ORG_APP_API_PATH}. */
export const ORG_API_PATH = ORG_PLATFORM_API_PATH
