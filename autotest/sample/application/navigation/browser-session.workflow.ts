import { LOGIN_TEXT } from '../../ui/pages/LoginPage';
import { AdminLayout } from '../../ui/pages/AdminLayout';
import {
  ACCESS_TOKEN_STORAGE_KEYS,
  MENU_LABELS,
  SHELL_PATHS,
  urlFor,
  type ShellId,
} from '../../ui/contracts/spa';
import type { SampleBrowserDriver } from '../../ui/ports/SampleBrowserDriver';

/**
 * Phiên trên trình duyệt — ADR realm-scope-lock D8 / T2: mỗi site một khoá localStorage,
 * đăng nhập / đăng xuất site này không ảnh hưởng site kia.
 */

export interface StoredAccessTokens {
  app: string | null;
  platform: string | null;
}

export interface ShellObservation {
  /** `pathname` sau khi trang ổn định. */
  pathname: string;
  /** Thấy layout (nút Đăng xuất) — `false` nghĩa là bị đưa về form đăng nhập. */
  signedIn: boolean;
}

const SIGNED_IN = { role: 'button', name: MENU_LABELS.logout } as const;
const LOGIN_FORM = { role: 'button', name: LOGIN_TEXT.submit } as const;

async function observe(driver: SampleBrowserDriver): Promise<ShellObservation> {
  const index = await driver.waitForFirstVisible([SIGNED_IN, LOGIN_FORM]);
  return { pathname: driver.pathname(), signedIn: index === 0 };
}

export async function readStoredAccessTokens(driver: SampleBrowserDriver): Promise<StoredAccessTokens> {
  return {
    app: await driver.readLocalStorage(ACCESS_TOKEN_STORAGE_KEYS.app),
    platform: await driver.readLocalStorage(ACCESS_TOKEN_STORAGE_KEYS.platform),
  };
}

/** Mở trang chủ của `shell` và cho biết còn phiên hay bị đưa về đăng nhập. */
export async function openShellHome(
  driver: SampleBrowserDriver,
  webUrl: string,
  shell: ShellId,
): Promise<ShellObservation> {
  await driver.goto(urlFor(webUrl, SHELL_PATHS[shell].home));
  return observe(driver);
}

/** Reload trang hiện tại rồi quan sát lại. */
export async function reloadAndObserve(driver: SampleBrowserDriver): Promise<ShellObservation> {
  await driver.reload();
  return observe(driver);
}

/** Đăng xuất shell đang mở (nút chân sidebar) — SPA đưa về trang đăng nhập của chính shell đó. */
export async function logoutShell(driver: SampleBrowserDriver, shell: ShellId): Promise<void> {
  await new AdminLayout(driver).logout();
  await driver.waitForPath(SHELL_PATHS[shell].login);
}
