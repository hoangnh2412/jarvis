import { MENU_LABELS } from '../contracts/spa';
import { SamplePage } from './SamplePage';

/**
 * Layout shell (`ShellAdminLayout` → `AdminLayout` của kit). Sidebar render hai bản (desktop + mobile `aria-hidden`);
 * chọn theo role + tên chính xác nên chỉ trúng bản desktop. Nhóm menu có con chỉ render con khi mở.
 * ADR realm-scope-lock D8: menu Platform chỉ có trang Platform.
 */
export class AdminLayout extends SamplePage {
  /** Layout đã hiện: nút Đăng xuất ở chân sidebar. */
  async expectLoaded(): Promise<void> {
    await this.driver.waitForRole('button', MENU_LABELS.logout);
  }

  /**
   * Mở nhóm menu `group` cho tới khi thấy link `child`.
   * Nhóm tự mở khi URL khớp một con, nên chỉ bấm khi con chưa hiện; bấm lại một lần nếu lần đầu trúng lúc nhóm vừa tự mở.
   */
  async expandGroup(group: string, child: string): Promise<void> {
    await this.expectLoaded();
    for (let attempt = 0; attempt < 2; attempt += 1) {
      if (await this.driver.isRoleVisible('link', child)) return;
      await this.driver.clickRoleExact('button', group);
      try {
        await this.driver.waitForRole('link', child, 3_000);
        return;
      } catch {
        // nhóm vừa bị đóng lại — thử lần nữa
      }
    }
    await this.driver.waitForRole('link', child);
  }

  async openLink(label: string, expectedPath: string, group?: string): Promise<void> {
    if (group) {
      await this.expandGroup(group, label);
    } else {
      await this.expectLoaded();
    }
    await this.driver.clickRoleExact('link', label);
    await this.driver.waitForPath(expectedPath);
  }

  /** Số link menu có tên chính xác `label` (nhóm chứa nó phải đang mở). */
  async countMenuLinks(label: string): Promise<number> {
    return this.driver.countRole('link', label);
  }

  async logout(): Promise<void> {
    await this.expectLoaded();
    await this.driver.clickRoleExact('button', MENU_LABELS.logout);
  }
}
