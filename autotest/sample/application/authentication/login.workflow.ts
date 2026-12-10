import { LoginPage, type AppLoginForm, type PlatformLoginForm } from '../../ui/pages/LoginPage';
import type { ShellId } from '../../ui/contracts/spa';
import type { SampleBrowserDriver } from '../../ui/ports/SampleBrowserDriver';

/**
 * Đăng nhập qua SPA (ADR realm-scope-lock D2, D8):
 * App tại `/app/login` (chọn tenant + org) → `/app/dashboard`; Platform tại `/platform/login` → `/platform/orgs`.
 */
export async function loginAppViaUi(driver: SampleBrowserDriver, webUrl: string, form: AppLoginForm): Promise<void> {
  const login = new LoginPage(driver);
  await login.open(webUrl, 'app');
  await login.submitApp(form);
  await login.waitForHome('app');
}

export async function loginPlatformViaUi(
  driver: SampleBrowserDriver,
  webUrl: string,
  form: PlatformLoginForm,
): Promise<void> {
  const login = new LoginPage(driver);
  await login.open(webUrl, 'platform');
  await login.submitPlatform(form);
  await login.waitForHome('platform');
}

export interface LoginFormObservation {
  /** `pathname` sau khi form hiện — trang đăng nhập không đẩy sang shell kia. */
  pathname: string;
  /** Form có ô chọn tenant + org (chỉ App). */
  hasScopeSelects: boolean;
}

/** Mở trang đăng nhập của `shell`, chờ form hiện, trả quan sát để spec assert. */
export async function openLoginForm(
  driver: SampleBrowserDriver,
  webUrl: string,
  shell: ShellId,
): Promise<LoginFormObservation> {
  const login = new LoginPage(driver);
  await login.open(webUrl, shell);
  return { pathname: driver.pathname(), hasScopeSelects: await login.hasScopeSelects() };
}
