import { MENU_LABELS, SHELL_PATHS, type ShellId } from '../../ui/contracts/spa';
import type { SampleBrowserDriver } from '../../ui/ports/SampleBrowserDriver';
import { AdminLayout } from '../../ui/pages/AdminLayout';
import { AppOrgListPage } from '../../ui/pages/AppOrgListPage';
import { FileManagerPage } from '../../ui/pages/FileManagerPage';
import { OrgListPage } from '../../ui/pages/OrgListPage';
import { OrgProfilePage } from '../../ui/pages/OrgProfilePage';
import { SettingPage } from '../../ui/pages/SettingPage';
import { TenantListPage } from '../../ui/pages/TenantListPage';

/** Mở trang qua menu sidebar của đúng shell (ADR realm-scope-lock D8 — menu theo site). */

export async function openSettings(driver: SampleBrowserDriver, shell: ShellId): Promise<void> {
  await new AdminLayout(driver).openLink(MENU_LABELS.settings, SHELL_PATHS[shell].settings);
  await new SettingPage(driver).expectLoaded();
}

export async function openAppFiles(driver: SampleBrowserDriver): Promise<void> {
  await new AdminLayout(driver).openLink(MENU_LABELS.files, SHELL_PATHS.app.files, MENU_LABELS.demoGroup);
  await new FileManagerPage(driver).expectLoaded();
}

export async function openAppOrgProfile(driver: SampleBrowserDriver): Promise<void> {
  await new AdminLayout(driver).openLink(MENU_LABELS.orgProfile, SHELL_PATHS.app.orgProfile, MENU_LABELS.systemGroup);
  await new OrgProfilePage(driver).expectLoaded();
}

export async function openPlatformTenants(driver: SampleBrowserDriver): Promise<void> {
  await new AdminLayout(driver).openLink(MENU_LABELS.tenants, SHELL_PATHS.platform.tenants, MENU_LABELS.platformGroup);
  await new TenantListPage(driver).expectLoaded();
}

export async function openPlatformOrgs(driver: SampleBrowserDriver): Promise<void> {
  await new AdminLayout(driver).openLink(MENU_LABELS.orgs, SHELL_PATHS.platform.orgs, MENU_LABELS.platformGroup);
  await new OrgListPage(driver).expectLoaded();
}

/** ORG-AC-026..034 — danh sách Org tự quản trị trong nhánh tenant đang làm việc (site App). */
export async function openAppOrgs(driver: SampleBrowserDriver): Promise<AppOrgListPage> {
  await new AdminLayout(driver).openLink(MENU_LABELS.orgs, SHELL_PATHS.app.orgs, MENU_LABELS.systemGroup);
  const page = new AppOrgListPage(driver);
  await page.expectLoaded();
  return page;
}

/**
 * Mở nhóm "Hệ thống" (mốc: link "Người dùng" có ở cả hai shell) rồi đếm từng nhãn cần soi.
 * Trả `{ nhãn: số link }` để spec assert có / không có (D8, T13).
 */
export async function readSystemMenu(
  driver: SampleBrowserDriver,
  labels: readonly string[],
): Promise<Record<string, number>> {
  const layout = new AdminLayout(driver);
  await layout.expandGroup(MENU_LABELS.systemGroup, MENU_LABELS.users);
  const counts: Record<string, number> = {};
  for (const label of labels) {
    counts[label] = await layout.countMenuLinks(label);
  }
  return counts;
}
