/**
 * Smoke API sau ADR realm-scope-lock (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - whoami vẫn công khai (D1, danh sách đóng);
 * - Settings App chỉ nhận phiên App (D1, D6) — header phạm vi trùng phiên = TH1 (D2);
 * - Settings Platform riêng, nhận phiên Platform (D6, T12);
 * - claim token theo vùng (D2, T4).
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS } from '../../config/env';
import { isReadOnlySession, orgIdClaim, realmClaim } from '../../application/authentication/session';
import { sameGuid } from '../../application/test-data/ids';

test.describe('Sample API @api @smoke', () => {
  test('whoami ẩn danh vẫn công khai @smoke', async ({ app }) => {
    // D1 — API công khai (danh sách đóng)
    const who = await app.auth.probeWhoAmI();
    expect(who.authenticated).toBe(false);
  });

  test.describe('phiên App', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('đăng nhập App: token realm=app, org_id = org đã chọn, không chỉ đọc @smoke', async ({ app, env }) => {
      // D2 — token App mang realm=app + org_id; tenant/org lấy từ hồ sơ tài khoản (T4)
      const session = await app.auth.loginApp();
      expect(realmClaim(session)).toBe('app');
      expect(sameGuid(session.tenantId, env.appTenantId), `tenantId=${session.tenantId}`).toBe(true);
      expect(sameGuid(session.orgId, env.appOrgId), `orgId=${session.orgId}`).toBe(true);
      expect(sameGuid(orgIdClaim(session), env.appOrgId), 'claim org_id').toBe(true);
      expect(isReadOnlySession(session)).toBe(false);
    });

    test('setting groups bằng Bearer App + header phạm vi trùng phiên @smoke', async ({ app }) => {
      // D1 + D6 — Settings App chỉ phiên App gọi được; header trùng phiên = TH1 (D2)
      const session = await app.auth.loginApp();
      const response = await app.settings.probeAppGroups(app.as(session));
      expectApiOk(response);
      expect(Array.isArray(response.body?.data)).toBe(true);
    });
  });

  test.describe('phiên Platform', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('đăng nhập Platform: token realm=platform, không có org_id @smoke', async ({ app }) => {
      // D1 + C4 — đăng nhập Platform không cần tenant/org
      const session = await app.auth.loginPlatform();
      expect(realmClaim(session)).toBe('platform');
      expect(orgIdClaim(session)).toBeUndefined();
    });

    test('Platform setting groups bằng Bearer Platform @smoke', async ({ app }) => {
      // D6 / T12 — `/platform/settings/groups`, cần Platform.Setting.View (admin wildcard)
      const session = await app.auth.loginPlatform();
      const response = await app.settings.probePlatformGroups(app.as(session));
      expectApiOk(response);
      expect(Array.isArray(response.body?.data)).toBe(true);
    });
  });
});
