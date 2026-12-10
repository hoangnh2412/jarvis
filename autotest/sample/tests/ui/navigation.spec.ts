/**
 * Smoke SPA theo hai site — ADR realm-scope-lock D2, D6, D8
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - App: `/app/login` chọn tenant + org (D2) → `/app/dashboard`, mở Cài đặt (Settings App, D6) và Files;
 * - Platform: `/platform/login` (C4) → `/platform/orgs`, mở Tenant và Organization (menu Platform, D8).
 */
import { test } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { ENV_GROUPS } from '../../config/env';

test.describe('SPA App @ui @smoke', () => {
  skipUnlessEnv(ENV_GROUPS.app);

  test('đăng nhập /app/login rồi mở Cài đặt, Files @smoke', async ({ web }) => {
    // D2 — chọn tenant + org trước khi đăng nhập; D6 — Settings App
    await web.loginApp();
    await web.app.openSettings();
    await web.app.openFiles();
  });
});

test.describe('SPA Platform @ui @smoke', () => {
  skipUnlessEnv(ENV_GROUPS.platform);

  test('đăng nhập /platform/login rồi mở Tenant, Organization @smoke', async ({ web }) => {
    // C4 — không cần tenant/org; D8 — menu Platform chỉ trang Platform
    await web.loginPlatform();
    await web.platform.openTenants();
    await web.platform.openOrgs();
  });

  test('Platform mở Cài đặt riêng', async ({ web }) => {
    // D6 — trang Settings của Platform gọi `/api/v1/platform/settings`
    await web.loginPlatform();
    await web.platform.openSettings();
  });
});
