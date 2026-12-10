import { SamplePage } from './SamplePage';

/**
 * `OrgProfilePage` (modules/orgs) trên shell App (`/app/org-profile`). Nhận diện bằng câu mô tả `profile.description`
 * (tiêu đề "Hồ sơ tổ chức" trùng nhãn menu nên không dùng). ADR realm-scope-lock D5.
 */
export class OrgProfilePage extends SamplePage {
  async expectLoaded(): Promise<void> {
    await this.driver.expectVisibleText('Hồ sơ của organization đang làm việc');
  }
}
