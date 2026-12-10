import { SHELL_PATHS, urlFor, type ShellId } from '../contracts/spa';
import { SamplePage } from './SamplePage';

/**
 * Trang đăng nhập identity (`modules/identity/frontend/src/pages/LoginPage.tsx`), mount tại `/app/login` và `/platform/login`.
 * Id `login-tenant`, `login-org`, `login-username`, `login-password` là id công khai của LoginPage (cũng nằm trong `LoginPageContext`).
 * ADR realm-scope-lock D2 (App chọn tenant + org trước khi đăng nhập), D8 (mỗi site một trang đăng nhập).
 */
export const LOGIN_SELECTORS = {
  tenant: '#login-tenant',
  org: '#login-org',
  username: '#login-username',
  password: '#login-password',
} as const;

export const LOGIN_TEXT = {
  submit: 'Đăng nhập',
  appTitle: 'Đăng nhập nghiệp vụ',
  platformTitle: 'Đăng nhập nền tảng',
} as const;

export interface AppLoginForm {
  userName: string;
  password: string;
  tenantId: string;
  orgId: string;
}

export interface PlatformLoginForm {
  userName: string;
  password: string;
}

export class LoginPage extends SamplePage {
  async open(webUrl: string, shell: ShellId): Promise<void> {
    await this.driver.goto(urlFor(webUrl, SHELL_PATHS[shell].login));
    await this.expectForm(shell);
  }

  /** Form của đúng shell đang hiện (tiêu đề h2 theo realm). */
  async expectForm(shell: ShellId): Promise<void> {
    await this.driver.waitForRole('heading', shell === 'app' ? LOGIN_TEXT.appTitle : LOGIN_TEXT.platformTitle);
    await this.driver.waitForRole('button', LOGIN_TEXT.submit);
  }

  /** Ô chọn tenant/org chỉ có ở form App. */
  async hasScopeSelects(): Promise<boolean> {
    const tenant = await this.driver.countRole('combobox', 'Tenant');
    const org = await this.driver.countRole('combobox', 'Organization');
    return tenant > 0 && org > 0;
  }

  /**
   * Chọn tenant rồi org (org nạp theo tenant), nhập tài khoản, bấm Đăng nhập.
   * `value` của option là Guid chữ thường do API trả — chuẩn hoá env (có thể copy chữ hoa).
   */
  async submitApp(form: AppLoginForm): Promise<void> {
    await this.driver.selectOption(LOGIN_SELECTORS.tenant, form.tenantId.toLowerCase());
    await this.driver.selectOption(LOGIN_SELECTORS.org, form.orgId.toLowerCase());
    await this.fillCredentials(form.userName, form.password);
    await this.driver.clickRoleExact('button', LOGIN_TEXT.submit);
  }

  async submitPlatform(form: PlatformLoginForm): Promise<void> {
    await this.fillCredentials(form.userName, form.password);
    await this.driver.clickRoleExact('button', LOGIN_TEXT.submit);
  }

  async waitForHome(shell: ShellId): Promise<void> {
    await this.driver.waitForPath(SHELL_PATHS[shell].home);
  }

  private async fillCredentials(userName: string, password: string): Promise<void> {
    await this.driver.fill(LOGIN_SELECTORS.username, userName);
    await this.driver.fill(LOGIN_SELECTORS.password, password);
  }
}
