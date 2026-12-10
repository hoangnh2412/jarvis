/**
 * Hợp đồng SPA host Sample (Sample/clients/web) theo ADR realm-scope-lock D8:
 * hai shell `/app/*` và `/platform/*`, mỗi shell một phiên localStorage riêng.
 * Nguồn: `routing/shellPaths.ts`, `auth/accessToken.ts`, `routing/buildShellNav.ts`.
 */
export type ShellId = 'app' | 'platform';

export const SHELL_PATHS = {
  app: {
    login: '/app/login',
    home: '/app/dashboard',
    settings: '/app/settings',
    files: '/app/files',
    orgProfile: '/app/org-profile',
    /** ORG-AC-026..034: quản trị tenant tự quản lý Org trong nhánh mình. */
    orgs: '/app/orgs',
  },
  platform: {
    login: '/platform/login',
    home: '/platform/orgs',
    orgs: '/platform/orgs',
    tenants: '/platform/tenants',
    settings: '/platform/settings',
  },
} as const;

/** Khoá localStorage access token theo shell (`TOKEN_STORAGE_KEYS` của SPA). */
export const ACCESS_TOKEN_STORAGE_KEYS = {
  app: 'jarvis.app.access_token',
  platform: 'jarvis.platform.access_token',
} as const satisfies Record<ShellId, string>;

/** Nhãn menu sidebar (`buildShellNav.ts`) — chọn theo role link/button + tên chính xác. */
export const MENU_LABELS = {
  settings: 'Cài đặt',
  logout: 'Đăng xuất',
  systemGroup: 'Hệ thống',
  users: 'Người dùng',
  // App
  demoGroup: 'Demo',
  files: 'Files',
  orgProfile: 'Hồ sơ tổ chức',
  orgStructure: 'Cơ cấu tổ chức',
  // Platform
  platformGroup: 'Platform',
  tenants: 'Tenant',
  orgs: 'Organization',
} as const;

export function urlFor(webUrl: string, path: string): string {
  return `${webUrl.replace(/\/+$/, '')}${path}`;
}
