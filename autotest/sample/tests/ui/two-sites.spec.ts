/**
 * T2 — Đăng nhập App và Platform trên cùng trình duyệt — ADR realm-scope-lock D8 (§5.8), D5, T13
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * mỗi site một phiên localStorage (`jarvis.app.*` / `jarvis.platform.*`); đăng nhập / đăng xuất site này
 * không ảnh hưởng site kia; menu Platform chỉ có trang Platform; App có "Hồ sơ tổ chức" (D5).
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { ENV_GROUPS } from '../../config/env';
import { MENU_LABELS, SHELL_PATHS } from '../../ui/contracts/spa';

test.describe('Hai site trên cùng trình duyệt @ui @two-sites', () => {
  test.describe('phiên', () => {
    skipUnlessEnv(ENV_GROUPS.app, ENV_GROUPS.platform);

    test('T2 — hai phiên cùng tồn tại; đăng xuất Platform không mất phiên App @smoke', async ({ web }) => {
      // D8 — mỗi site lưu phiên riêng
      await test.step('đăng nhập App', async () => {
        await web.loginApp();
      });

      await test.step('mở /platform/login thấy form Platform, không bị đẩy về /app', async () => {
        // D8 — phiên App không tính là phiên Platform
        const form = await web.openLoginForm('platform');
        expect(form.pathname).toBe(SHELL_PATHS.platform.login);
        expect(form.hasScopeSelects).toBe(false);
      });

      await test.step('đăng nhập Platform', async () => {
        await web.loginPlatform();
      });

      await test.step('localStorage có cả hai khoá access token', async () => {
        const tokens = await web.session.readTokens();
        expect(tokens.app, 'thiếu jarvis.app.access_token').toBeTruthy();
        expect(tokens.platform, 'thiếu jarvis.platform.access_token').toBeTruthy();
        expect(tokens.app).not.toBe(tokens.platform);
      });

      await test.step('reload Platform vẫn còn phiên', async () => {
        expect(await web.session.reload()).toEqual({ pathname: SHELL_PATHS.platform.home, signedIn: true });
      });

      await test.step('mở và reload App vẫn còn phiên', async () => {
        expect(await web.session.openHome('app')).toEqual({ pathname: SHELL_PATHS.app.home, signedIn: true });
        expect(await web.session.reload()).toEqual({ pathname: SHELL_PATHS.app.home, signedIn: true });
      });

      await test.step('đăng xuất Platform chỉ xoá khoá Platform', async () => {
        await web.session.openHome('platform');
        await web.session.logout('platform');
        const tokens = await web.session.readTokens();
        expect(tokens.platform).toBeNull();
        expect(tokens.app, 'đăng xuất Platform làm mất phiên App').toBeTruthy();
      });

      await test.step('App vẫn còn phiên; Platform đòi đăng nhập lại', async () => {
        expect(await web.session.openHome('app')).toEqual({ pathname: SHELL_PATHS.app.home, signedIn: true });
        expect(await web.session.openHome('platform')).toEqual({
          pathname: SHELL_PATHS.platform.login,
          signedIn: false,
        });
      });
    });
  });

  test.describe('menu Platform', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('nhóm "Hệ thống" không có "Cơ cấu tổ chức" / "Hồ sơ tổ chức"', async ({ web }) => {
      // D8 / T13 — menu Platform chỉ chứa trang Platform
      await web.loginPlatform();
      const menu = await web.readSystemMenu([MENU_LABELS.users, MENU_LABELS.orgStructure, MENU_LABELS.orgProfile]);
      expect(menu[MENU_LABELS.users], 'nhóm Hệ thống chưa mở').toBeGreaterThan(0);
      expect(menu[MENU_LABELS.orgStructure]).toBe(0);
      expect(menu[MENU_LABELS.orgProfile]).toBe(0);
    });
  });

  test.describe('menu App', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('nhóm "Hệ thống" có "Hồ sơ tổ chức", "Cơ cấu tổ chức"; mở được Hồ sơ tổ chức', async ({ web }) => {
      // D5 — hồ sơ Org chỉ ở App; cơ cấu tổ chức thuộc App (D8)
      await web.loginApp();
      const menu = await web.readSystemMenu([MENU_LABELS.orgProfile, MENU_LABELS.orgStructure]);
      expect(menu[MENU_LABELS.orgProfile]).toBe(1);
      expect(menu[MENU_LABELS.orgStructure]).toBe(1);
      await web.app.openOrgProfile();
    });
  });
});
