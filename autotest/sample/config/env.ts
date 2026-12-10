/**
 * Cấu hình môi trường của sample autotest — đúng 8 biến, tiền tố theo phạm vi (COMMON_ / APP_ / PLATFORM_).
 *
 * Mọi tài khoản, GUID tenant/org đều đọc từ biến môi trường (`.env` hoặc CI) — không hard-code trong spec.
 * Biến nào trống thì spec cần nó tự `test.skip` kèm lý do (xem `drivers/playwright/fixtures/env-guard.ts`).
 * Dữ liệu phụ (tenant/org để khoá, tenant con, admin ban đầu) do spec TỰ TẠO bằng phiên PLATFORM_* — không có biến riêng.
 * ADR realm-scope-lock (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md) D1–D4.
 */
export interface SampleEnv {
  /** Gốc API Host (`COMMON_API_URL`). */
  apiUrl: string;
  /** Gốc SPA (`COMMON_WEB_URL`); trống thì dùng `apiUrl`. */
  webUrl: string;

  /** Tài khoản App (đăng nhập `/app/account/login` với X-Tenant-Id + X-Org-Id). */
  appUserName: string;
  appPassword: string;
  appTenantId: string;
  appOrgId: string;

  /** Tài khoản Platform (đăng nhập `/platform/account/login`, không cần tenant/org — C4). */
  platformUserName: string;
  platformPassword: string;
}

/** Tên biến môi trường tương ứng từng trường — dùng cho thông báo skip. */
export const ENV_VAR_NAMES = {
  apiUrl: 'COMMON_API_URL',
  webUrl: 'COMMON_WEB_URL',
  appUserName: 'APP_USERNAME',
  appPassword: 'APP_PASSWORD',
  appTenantId: 'APP_TENANT_ID',
  appOrgId: 'APP_ORG_ID',
  platformUserName: 'PLATFORM_USERNAME',
  platformPassword: 'PLATFORM_PASSWORD',
} as const satisfies Record<keyof SampleEnv, string>;

export type SampleEnvKey = keyof SampleEnv;

/** Nhóm biến hay đi cùng nhau. */
export const ENV_GROUPS = {
  app: ['appUserName', 'appPassword', 'appTenantId', 'appOrgId'],
  platform: ['platformUserName', 'platformPassword'],
} as const satisfies Record<string, readonly SampleEnvKey[]>;

function read(name: string): string {
  return (process.env[name] ?? '').trim();
}

/** Biến chung không có giá trị thay thế: thiếu thì không spec nào chạy được → báo lỗi ngay, không tự đoán URL. */
function readRequired(name: string): string {
  const value = read(name);
  if (!value) {
    throw new Error(`Thiếu biến môi trường bắt buộc: ${name} (xem autotest/sample/.env.example).`);
  }
  return value;
}

export function loadEnv(): SampleEnv {
  return {
    apiUrl: readRequired(ENV_VAR_NAMES.apiUrl),
    webUrl: readRequired(ENV_VAR_NAMES.webUrl),
    appUserName: read(ENV_VAR_NAMES.appUserName),
    appPassword: read(ENV_VAR_NAMES.appPassword),
    appTenantId: read(ENV_VAR_NAMES.appTenantId),
    appOrgId: read(ENV_VAR_NAMES.appOrgId),
    platformUserName: read(ENV_VAR_NAMES.platformUserName),
    platformPassword: read(ENV_VAR_NAMES.platformPassword),
  };
}

/** Tên các biến môi trường còn trống trong `keys`. */
export function missingEnv(env: SampleEnv, keys: readonly SampleEnvKey[]): string[] {
  return keys.filter((key) => !env[key]).map((key) => ENV_VAR_NAMES[key]);
}
