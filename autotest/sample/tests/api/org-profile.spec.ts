/**
 * Hồ sơ Org đang làm việc — ADR realm-scope-lock D5 (§5.5) / T11
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * chỉ xem và sửa (GET/PUT `/api/v1/app/org-profile`), không có tạo (POST); mã/tên Org chỉ đọc, lấy từ catalog Master (D3).
 * PUT đổi dữ liệu chung của org → chạy tuần tự và trả lại `core` ban đầu khi xong.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS } from '../../config/env';
import { withCoreChanges } from '../../application/org-profile/org-profile.workflow';
import { sameGuid, uniqueText } from '../../application/test-data/ids';

test.describe('Hồ sơ Org @api @org-profile', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.app);

  test('GET trả org.id / org.code / org.name của org đang làm việc', async ({ app, env }) => {
    // D5 — chưa lưu thì hồ sơ trống kèm mã, tên Org; chủ hồ sơ = org của phạm vi request
    const caller = app.as(await app.auth.loginApp());
    const response = await app.orgProfile.probeGet(caller);
    expectApiOk(response);
    const profile = response.body?.data;
    expect(profile, 'GET /app/org-profile không có data').toBeTruthy();
    expect(sameGuid(profile?.org.id, env.appOrgId)).toBe(true);
    expect(profile?.org.code, 'org.code trống — org không có trên catalog Master?').toBeTruthy();
    expect(profile?.org.name).toBeTruthy();
    expect(profile?.core).toBeTruthy();
  });

  test.describe('đối chiếu catalog Platform', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('org.code / org.name khớp Org trên Master', async ({ app, env }) => {
      // D3 + D5 — mã, tên Org đổi ở Platform; App chỉ xem
      const profile = await app.orgProfile.get(app.as(await app.auth.loginApp()));
      const orgs = await app.catalog.listPlatformOrgs(app.as(await app.auth.loginPlatform()), env.appTenantId);
      const catalogOrg = orgs.find((org) => sameGuid(org.id, env.appOrgId));
      expect(catalogOrg, 'APP_ORG_ID không có trong /platform/orgs?tenantId=APP_TENANT_ID').toBeTruthy();
      expect(profile.org.code).toBe(catalogOrg?.code);
      expect(profile.org.name).toBe(catalogOrg?.name);
    });
  });

  test('PUT 2 lần rồi GET lại thấy giá trị mới; org chỉ đọc', async ({ app }) => {
    // D5 / T11 — lưu lần đầu tạo hồ sơ, các lần sau cập nhật (một bản ghi)
    const caller = app.as(await app.auth.loginApp());
    const original = await app.orgProfile.get(caller);
    try {
      const firstAddress = uniqueText('autotest-dia-chi-1');
      const first = await app.orgProfile.save(caller, withCoreChanges(original, { address: firstAddress }));
      expect(first.core.address).toBe(firstAddress);

      const secondAddress = uniqueText('autotest-dia-chi-2');
      const second = await app.orgProfile.save(caller, withCoreChanges(first, { address: secondAddress }));
      expect(second.core.address).toBe(secondAddress);

      const reread = await app.orgProfile.get(caller);
      expect(reread.core.address).toBe(secondAddress);
      expect(reread.org).toEqual(original.org);
    } finally {
      await app.orgProfile.save(caller, { core: original.core });
    }
  });

  test('không có POST (không có thao tác tạo) → 404/405', async ({ app }) => {
    // D5 / T11 — chỉ GET/PUT
    const caller = app.as(await app.auth.loginApp());
    const response = await app.orgProfile.probeCreate(caller, { core: { address: uniqueText('autotest-post') } });
    expect([404, 405], `${response.url} → HTTP ${response.status}`).toContain(response.status);
  });
});
