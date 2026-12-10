import { SamplePage } from './SamplePage';

/**
 * `SettingPage` (modules/settings) qua `ShellSettingPage`: App gọi `/api/v1/settings`, Platform gọi `/api/v1/platform/settings`
 * (ADR realm-scope-lock D6). Cùng một tiêu đề trên hai shell.
 */
export class SettingPage extends SamplePage {
  async expectLoaded(): Promise<void> {
    await this.driver.expectVisibleText('Cấu hình hệ thống');
  }
}
