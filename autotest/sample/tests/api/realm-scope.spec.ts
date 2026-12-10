/**
 * Vùng Platform / App và phạm vi tenant/org — ADR realm-scope-lock
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - D1 §5.1: phiên sai vùng → 403 97001 (danh tính máy / API key: unit test backend); chưa đăng nhập → 401 99401 (T6);
 * - D2 §5.2: TH1–TH4 (97002, 97003), header trùng phiên = TH1; Platform bỏ qua header (T7);
 *   đăng nhập App thiếu tenant 98016 / thiếu org 98017 / sai tài khoản 98001 (T8);
 * - D3 §5.3: Platform đọc catalog; `/app/tenants` không có connection string (T10).
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { expectApiError, expectApiOk, expectClientError } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS } from '../../config/env';
import { AccountErrorCode, BaseErrorCode, ScopeErrorCode } from '../../integrations/contracts/error-codes';
import { buildScopeHeaders } from '../../integrations/contracts/scope-headers';
import { sameGuid, unknownGuid, wrongPassword } from '../../application/test-data/ids';

test.describe('Realm Platform / App @api @realm', () => {
  test.describe('chưa đăng nhập → 401 99401', () => {
    test('API App /settings/groups', async ({ app }) => {
      // D1 §5.1 — chưa đăng nhập: 401 (trừ API công khai)
      const response = await app.settings.probeAppGroups(app.anonymous);
      expectApiError(response, 401, BaseErrorCode.Unauthorized);
    });

    test('API Platform /platform/tenants', async ({ app }) => {
      // D1 §5.1
      const response = await app.catalog.probePlatformTenants(app.anonymous);
      expectApiError(response, 401, BaseErrorCode.Unauthorized);
    });
  });

  test.describe('phiên App gọi API Platform → 403 97001', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('phiên App gọi /platform/tenants', async ({ app }) => {
      // D1 / T6 — phiên App, API Platform
      const session = await app.auth.loginApp();
      const response = await app.catalog.probePlatformTenants(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });

    test('phiên App gọi /platform/orgs', async ({ app }) => {
      // D1 / P1 — người dùng App không đọc được org của mọi tenant
      const session = await app.auth.loginApp();
      const response = await app.catalog.probePlatformOrgs(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });

    test('phiên App gọi /platform/settings/groups', async ({ app }) => {
      // D1 + D6 — Settings Platform chỉ phiên Platform
      const session = await app.auth.loginApp();
      const response = await app.settings.probePlatformGroups(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });
  });

  test.describe('phiên Platform gọi API App → 403 97001', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('phiên Platform gọi /settings/groups', async ({ app }) => {
      // D1 / T6 — phiên Platform, API App
      const session = await app.auth.loginPlatform();
      const response = await app.settings.probeAppGroups(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });

    test('phiên Platform gọi /app/org-profile', async ({ app }) => {
      // D1 + D5 — hồ sơ Org là API App
      const session = await app.auth.loginPlatform();
      const response = await app.orgProfile.probeGet(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });

    test('phiên Platform gọi /app/tenants', async ({ app }) => {
      // D1 + D3 — `/app/tenants` thuộc vùng App
      const session = await app.auth.loginPlatform();
      const response = await app.catalog.probeAppTenants(app.as(session));
      expectApiError(response, 403, ScopeErrorCode.RealmMismatch);
    });
  });

  test.describe('phạm vi App TH1–TH4 trên /settings/groups', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('TH1 — không gửi tenant/org → 200', async ({ app }) => {
      // D2 TH1 — dùng tenant/org trong phiên
      const session = await app.auth.loginApp();
      const response = await app.settings.probeAppGroups(app.as(session, { scopeHeaders: false }));
      expectApiOk(response);
    });

    test('header trùng phiên → 200 (xử lý như TH1)', async ({ app }) => {
      // D2 §5.2 — tenant/org gửi kèm trùng phiên = TH1, không tra khoá (T7)
      const session = await app.auth.loginApp();
      const headers = buildScopeHeaders({ tenantId: session.tenantId, orgId: session.orgId });
      const response = await app.settings.probeAppGroups(app.as(session, { scopeHeaders: false }), headers);
      expectApiOk(response);
    });

    test('TH3 — chỉ gửi X-Tenant-Id (trùng phiên) → 403 97003', async ({ app }) => {
      // D2 TH3 — áp dụng cả khi tenant trùng phiên (chốt 2026-11-19)
      const session = await app.auth.loginApp();
      const headers = buildScopeHeaders({ tenantId: session.tenantId });
      const response = await app.settings.probeAppGroups(app.as(session, { scopeHeaders: false }), headers);
      expectApiError(response, 403, ScopeErrorCode.OrgRequired);
    });

    test('TH4 — org không tồn tại → 403 97002', async ({ app }) => {
      // D2 TH4 — org phải thuộc tenant trong phiên; mọi lý do sai phạm vi cùng một mã
      const session = await app.auth.loginApp();
      const headers = buildScopeHeaders({ orgId: unknownGuid() });
      const response = await app.settings.probeAppGroups(app.as(session, { scopeHeaders: false }), headers);
      expectApiError(response, 403, ScopeErrorCode.OutOfScope);
    });

    test('TH2 — tenant ngoài cây của phiên → 403 97002', async ({ app }) => {
      // D2 TH2 — tenant phải là tenant phiên hoặc tenant con; không lộ tenant nào tồn tại
      const session = await app.auth.loginApp();
      const headers = buildScopeHeaders({ tenantId: unknownGuid(), orgId: unknownGuid() });
      const response = await app.settings.probeAppGroups(app.as(session, { scopeHeaders: false }), headers);
      expectApiError(response, 403, ScopeErrorCode.OutOfScope);
    });
  });

  test.describe('đăng nhập App', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('thiếu X-Org-Id → 400 98017', async ({ app, env }) => {
      // D2 [Kỹ thuật] / T8 — LoginOrgRequired
      const response = await app.auth.attemptLoginApp({
        userName: env.appUserName,
        password: env.appPassword,
        tenantId: env.appTenantId,
      });
      expectApiError(response, 400, AccountErrorCode.LoginOrgRequired);
    });

    test('thiếu X-Tenant-Id → 400 98016', async ({ app, env }) => {
      // D2 [Kỹ thuật] — LoginTenantRequired (Host test không gắn domain tenant)
      const response = await app.auth.attemptLoginApp({
        userName: env.appUserName,
        password: env.appPassword,
        orgId: env.appOrgId,
      });
      expectApiError(response, 400, AccountErrorCode.LoginTenantRequired);
    });

    test('sai mật khẩu → 98001', async ({ app, env }) => {
      // D2 / T8 — InvalidCredentials; kiểm khoá chỉ sau khi mật khẩu đúng
      const response = await app.auth.attemptLoginApp({
        userName: env.appUserName,
        password: wrongPassword(),
        tenantId: env.appTenantId,
        orgId: env.appOrgId,
      });
      expectClientError(response, AccountErrorCode.InvalidCredentials);
    });

    test('org không tồn tại trong tenant → 98004', async ({ app, env }) => {
      // D2 / D4 §5.4 — OrgUnavailable ("không tồn tại"); org thật nhưng khác user.OrgId → 98001 (T8, unit test)
      const response = await app.auth.attemptLoginApp({
        userName: env.appUserName,
        password: env.appPassword,
        tenantId: env.appTenantId,
        orgId: unknownGuid(),
      });
      expectClientError(response, AccountErrorCode.OrgUnavailable);
    });
  });

  test.describe('đăng nhập Platform', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('sai mật khẩu → 98001', async ({ app, env }) => {
      // D1 / T4 — đăng nhập Platform không cần tenant/org (C4)
      const response = await app.auth.attemptLoginPlatform({
        userName: env.platformUserName,
        password: wrongPassword(),
      });
      expectClientError(response, AccountErrorCode.InvalidCredentials);
    });
  });

  test.describe('catalog Platform (Master)', () => {
    skipUnlessEnv(ENV_GROUPS.platform);

    test('Platform list tenants → 200', async ({ app }) => {
      // D3 — Platform đọc đủ catalog tenant
      const session = await app.auth.loginPlatform();
      const response = await app.catalog.probePlatformTenants(app.as(session));
      expectApiOk(response);
      expect(Array.isArray(response.body?.data)).toBe(true);
    });

    test('Platform list orgs → 200', async ({ app }) => {
      // D3 — Org nằm trên Master, Platform đọc toàn catalog
      const session = await app.auth.loginPlatform();
      const response = await app.catalog.probePlatformOrgs(app.as(session));
      expectApiOk(response);
      expect(Array.isArray(response.body?.data)).toBe(true);
    });

    test('Platform bỏ qua X-Tenant-Id / X-Org-Id gửi kèm → 200', async ({ app }) => {
      // D2 §5.2 / T7 — request Platform bỏ qua tenant/org gửi kèm
      const session = await app.auth.loginPlatform();
      const headers = buildScopeHeaders({ tenantId: unknownGuid(), orgId: unknownGuid() });
      const response = await app.catalog.probePlatformTenants(app.as(session), headers);
      expectApiOk(response);
    });
  });

  test.describe('catalog Platform chứa tenant/org của App', () => {
    skipUnlessEnv(ENV_GROUPS.platform, ENV_GROUPS.app);

    test('tenant APP_TENANT_ID và org APP_ORG_ID có trên Master', async ({ app, env }) => {
      // D3 — Tenant và Org lưu trên Master; lọc org theo tenantId
      const platform = app.as(await app.auth.loginPlatform());
      const tenants = await app.catalog.listPlatformTenants(platform);
      expect(tenants.some((tenant) => sameGuid(tenant.id, env.appTenantId))).toBe(true);
      const orgs = await app.catalog.listPlatformOrgs(platform, env.appTenantId);
      expect(orgs.some((org) => sameGuid(org.id, env.appOrgId))).toBe(true);
      expect(orgs.every((org) => sameGuid(org.tenantId, env.appTenantId))).toBe(true);
    });
  });

  test.describe('/app/tenants (App)', () => {
    skipUnlessEnv(ENV_GROUPS.app);

    test('200, có tenant của phiên, không có field connectionString', async ({ app }) => {
      // D3 / T10 — DTO App riêng, giới hạn theo cây tenant của phiên
      const session = await app.auth.loginApp();
      const response = await app.catalog.probeAppTenants(app.as(session));
      expectApiOk(response);
      const tenants = response.body?.data ?? [];
      expect(tenants.length).toBeGreaterThan(0);
      expect(tenants.some((tenant) => sameGuid(tenant.id, session.tenantId))).toBe(true);
      for (const tenant of tenants) {
        expect(Object.keys(tenant)).not.toContain('connectionString');
      }
    });
  });
});
