import type { SampleEnv } from '../config/env';
import type { LoginCredentials } from '../integrations/contracts/models';
import type { AppLoginInput } from '../application/authentication/session';
import {
  loginAppViaUi,
  loginPlatformViaUi,
  openLoginForm,
  type LoginFormObservation,
} from '../application/authentication/login.workflow';
import {
  openAppFiles,
  openAppOrgProfile,
  openAppOrgs,
  openPlatformOrgs,
  openPlatformTenants,
  openSettings,
  readSystemMenu,
} from '../application/navigation/open-pages.workflow';
import type { AppOrgListPage } from '../ui/pages/AppOrgListPage';
import {
  logoutShell,
  openShellHome,
  readStoredAccessTokens,
  reloadAndObserve,
  type ShellObservation,
  type StoredAccessTokens,
} from '../application/navigation/browser-session.workflow';
import type { ShellId } from '../ui/contracts/spa';
import type { SampleBrowserDriver } from '../ui/ports/SampleBrowserDriver';

/** Facade UI cho spec — spec chỉ gọi workflow qua đây, không tự chọn selector. ADR realm-scope-lock D2, D5, D8. */
export type SampleWeb = {
  env: SampleEnv;
  /** Đăng nhập `/app/login` (chọn tenant + org); trường bỏ trống lấy APP_* trong env. */
  loginApp(input?: Partial<AppLoginInput>): Promise<void>;
  /** Đăng nhập `/platform/login`; trường bỏ trống lấy PLATFORM_* trong env. */
  loginPlatform(input?: Partial<LoginCredentials>): Promise<void>;
  openLoginForm(shell: ShellId): Promise<LoginFormObservation>;

  app: {
    openSettings(): Promise<void>;
    openFiles(): Promise<void>;
    openOrgProfile(): Promise<void>;
    /** ORG-AC-026..034 — mở danh sách Org tự quản trị, trả page object để spec thao tác tiếp. */
    openOrgs(): Promise<AppOrgListPage>;
  };
  platform: {
    openTenants(): Promise<void>;
    openOrgs(): Promise<void>;
    openSettings(): Promise<void>;
  };
  /** Đếm link trong nhóm menu "Hệ thống" của shell đang mở. */
  readSystemMenu(labels: readonly string[]): Promise<Record<string, number>>;

  session: {
    openHome(shell: ShellId): Promise<ShellObservation>;
    reload(): Promise<ShellObservation>;
    readTokens(): Promise<StoredAccessTokens>;
    logout(shell: ShellId): Promise<void>;
  };
};

function required(value: string, name: string): string {
  if (!value) {
    throw new Error(`Thiếu ${name} — spec phải skip trước khi gọi`);
  }
  return value;
}

export function bootstrapWeb(driver: SampleBrowserDriver, env: SampleEnv): SampleWeb {
  return {
    env,
    loginApp: (input = {}) =>
      loginAppViaUi(driver, env.webUrl, {
        userName: input.userName ?? env.appUserName,
        password: input.password ?? env.appPassword,
        tenantId: required(input.tenantId ?? env.appTenantId, 'APP_TENANT_ID'),
        orgId: required(input.orgId ?? env.appOrgId, 'APP_ORG_ID'),
      }),
    loginPlatform: (input = {}) =>
      loginPlatformViaUi(driver, env.webUrl, {
        userName: input.userName ?? env.platformUserName,
        password: input.password ?? env.platformPassword,
      }),
    openLoginForm: (shell) => openLoginForm(driver, env.webUrl, shell),

    app: {
      openSettings: () => openSettings(driver, 'app'),
      openFiles: () => openAppFiles(driver),
      openOrgProfile: () => openAppOrgProfile(driver),
      openOrgs: () => openAppOrgs(driver),
    },
    platform: {
      openTenants: () => openPlatformTenants(driver),
      openOrgs: () => openPlatformOrgs(driver),
      openSettings: () => openSettings(driver, 'platform'),
    },
    readSystemMenu: (labels) => readSystemMenu(driver, labels),

    session: {
      openHome: (shell) => openShellHome(driver, env.webUrl, shell),
      reload: () => reloadAndObserve(driver),
      readTokens: () => readStoredAccessTokens(driver),
      logout: (shell) => logoutShell(driver, shell),
    },
  };
}
