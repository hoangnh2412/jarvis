import { SamplePage } from './SamplePage';

/**
 * `OrgListPage` (modules/orgs) trên shell Platform (`/platform/orgs`, trang chủ Platform). Trang ẩn header (`showHeader={false}`),
 * nên nhận diện bằng ô lọc mức khoá (`aria-label` = `lock.filterLabel`) — luôn hiện, không phụ thuộc quyền ghi. ADR realm-scope-lock D3, D4.
 */
export class OrgListPage extends SamplePage {
  async expectLoaded(): Promise<void> {
    await this.driver.waitForRole('combobox', 'Mức khoá');
  }
}
