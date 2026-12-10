import { SamplePage } from './SamplePage';

/** `TenantListPage` của kit trên shell Platform (`/platform/tenants`) — tiêu đề `routes.list`. ADR realm-scope-lock D3. */
export class TenantListPage extends SamplePage {
  async expectLoaded(): Promise<void> {
    await this.driver.expectVisibleText('Danh sách tenant');
  }
}
