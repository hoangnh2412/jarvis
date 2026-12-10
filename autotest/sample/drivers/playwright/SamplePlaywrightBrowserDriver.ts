import type { Locator, Page } from '@playwright/test';
import { PlaywrightBrowserDriver } from '@jarvis/autotest.playwright';
import type {
  RoleTarget,
  SampleAriaRole,
  SampleAriaScopeRole,
  SampleBrowserDriver,
} from '../../ui/ports/SampleBrowserDriver';

type StorageGlobal = { localStorage: { getItem(key: string): string | null } };

/** Adapter Playwright cho `SampleBrowserDriver` — kế thừa driver của satellite, thêm thao tác riêng sample. */
export class SamplePlaywrightBrowserDriver extends PlaywrightBrowserDriver implements SampleBrowserDriver {
  constructor(private readonly pwPage: Page) {
    super(pwPage);
  }

  private byRole(role: SampleAriaRole, name: string): Locator {
    return this.pwPage.getByRole(role, { name, exact: true });
  }

  async selectOption(selector: string, value: string): Promise<void> {
    await this.pwPage.locator(selector).selectOption(value);
  }

  async clickRoleExact(role: SampleAriaRole, name: string): Promise<void> {
    await this.byRole(role, name).first().click();
  }

  async waitForRole(role: SampleAriaRole, name: string, timeoutMs?: number): Promise<void> {
    await this.byRole(role, name).first().waitFor({ state: 'visible', timeout: timeoutMs });
  }

  async isRoleVisible(role: SampleAriaRole, name: string): Promise<boolean> {
    return this.byRole(role, name).first().isVisible();
  }

  async countRole(role: SampleAriaRole, name: string): Promise<number> {
    return this.byRole(role, name).count();
  }

  /**
   * Phạm vi quét so khớp **chứa** (không `exact`) — tên dialog/dòng bảng dài, không cần khớp tuyệt đối.
   * `.first()` ngay tại đây (không chỉ ở điểm dùng cuối) — nhiều phạm vi cùng khớp `scopeName` thì luôn
   * cố định về phạm vi đầu tiên trước khi truy vấn tiếp bên trong, tránh gộp nhầm sang phạm vi khác.
   */
  private byScope(scopeRole: SampleAriaScopeRole, scopeName: string): Locator {
    return this.pwPage.getByRole(scopeRole, { name: scopeName }).first();
  }

  async clickRoleWithin(
    scopeRole: SampleAriaScopeRole,
    scopeName: string,
    role: SampleAriaRole,
    name: string,
  ): Promise<void> {
    await this.byScope(scopeRole, scopeName)
      .getByRole(role, { name, exact: true })
      .first()
      .click();
  }

  async rowContainsText(rowText: string, innerText: string): Promise<boolean> {
    const row = this.byScope('row', rowText);
    return (await row.getByText(innerText).count()) > 0;
  }

  async waitForFirstVisible(targets: readonly RoleTarget[], timeoutMs?: number): Promise<number> {
    if (!targets.length) {
      throw new Error('waitForFirstVisible cần ít nhất một đích');
    }
    const locators = targets.map((target) => this.byRole(target.role, target.name).first());
    const combined = locators.slice(1).reduce((acc, locator) => acc.or(locator), locators[0]);
    await combined.first().waitFor({ state: 'visible', timeout: timeoutMs });
    for (let index = 0; index < locators.length; index += 1) {
      if (await locators[index].isVisible()) return index;
    }
    return -1;
  }

  async reload(): Promise<void> {
    await this.pwPage.reload();
  }

  pathname(): string {
    return new URL(this.pwPage.url()).pathname;
  }

  async readLocalStorage(key: string): Promise<string | null> {
    return this.pwPage.evaluate(
      (storageKey) => (globalThis as unknown as StorageGlobal).localStorage.getItem(storageKey),
      key,
    );
  }
}

export function createSamplePlaywrightBrowserDriver(page: Page): SamplePlaywrightBrowserDriver {
  return new SamplePlaywrightBrowserDriver(page);
}
