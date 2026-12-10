/**
 * Khoá Tenant / Org 2 mức — ADR realm-scope-lock D4 (§5.4) / T9
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - khoá ghi → đăng nhập được, token `access_mode=readonly`, ghi → 403 97004, đọc → 200;
 * - khoá đọc-ghi → đăng nhập 403 98014 (tenant) / 98015 (org);
 * - khoá tenant lan xuống org (`effectiveLockLevel`); tài khoản Platform không bị ảnh hưởng;
 * - `PATCH …/lock` thiếu / sai `level` → 400 99400.
 * Dữ liệu: spec TỰ TẠO (như `@catalog`, `@child-tenant`) bằng phiên PLATFORM_* — tenant gốc mã `at-…` (admin ban đầu ngẫu nhiên)
 * và một org trong tenant đó; admin ban đầu của org là "user App bị khoá" (đăng nhập với X-Tenant-Id/X-Org-Id vừa tạo).
 * Host phải có `IPlatformCatalogAdminProvisioner` (D3) — thiếu `initialAdmin` trong response thì fail rõ ở `beforeAll`.
 * Đổi trạng thái dùng chung → chạy tuần tự; mỗi case trả mức khoá về `none` (finally). Không có API xoá (D4) nên `afterAll`
 * khoá tenant vừa tạo ở mức `readWrite` (dọn). Chỉ cần PLATFORM_*, không đụng APP_*.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { withStandaloneApp } from '../../drivers/playwright/fixtures/standalone-app';
import { expectApiError, expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS, loadEnv, missingEnv } from '../../config/env';
import { AccountErrorCode, BaseErrorCode, ScopeErrorCode } from '../../integrations/contracts/error-codes';
import type { CatalogAdminAccountInput } from '../../integrations/contracts/models';
import { isReadOnlySession, type AppLoginInput } from '../../application/authentication/session';
import { createdOrgId, createdTenantId, requireProvisionedOrg } from '../../application/catalog/provision.workflow';
import { newCatalogAdmin, newCatalogCode, sameGuid, unknownGuid } from '../../application/test-data/ids';
import type { SampleApp } from '../../composition/bootstrap';

/** Tenant + org + admin org do `beforeAll` tạo; `afterAll` chỉ khoá tenant đã ghi ở đây. */
const created: { tenantId?: string; orgId?: string; orgAdmin?: CatalogAdminAccountInput } = {};

interface LockFixture {
  tenantId: string;
  orgId: string;
  orgAdmin: CatalogAdminAccountInput;
}

function requireCreated(): LockFixture {
  if (!created.tenantId || !created.orgId || !created.orgAdmin) {
    throw new Error('beforeAll chưa tạo được tenant / org / admin org để khoá (xem lỗi ở hook)');
  }
  return { tenantId: created.tenantId, orgId: created.orgId, orgAdmin: created.orgAdmin };
}

/** User App bị khoá = admin ban đầu của org vừa tạo, đăng nhập đúng tenant/org đó. */
function lockUser(): AppLoginInput {
  const { tenantId, orgId, orgAdmin } = requireCreated();
  return { userName: orgAdmin.username, password: orgAdmin.password, tenantId, orgId };
}

function envReady(): boolean {
  return missingEnv(loadEnv(), ENV_GROUPS.platform).length === 0;
}

/** Phiên chỉ đọc: GET hồ sơ Org 200, PUT 403 97004 (D4 — filter chỉ đọc MVC). */
async function expectReadOnlyAccess(app: SampleApp): Promise<void> {
  const session = await app.auth.loginApp(lockUser());
  expect(isReadOnlySession(session), 'token thiếu access_mode=readonly').toBe(true);
  const caller = app.as(session);

  const read = await app.orgProfile.probeGet(caller);
  expectApiOk(read);
  const core = read.body?.data?.core ?? {};

  const write = await app.orgProfile.probeSave(caller, { core });
  expectApiError(write, 403, ScopeErrorCode.ReadOnly);
}

test.describe('Khoá tenant / org @api @lock', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.platform);

  test.describe('PATCH lock — body', () => {
    test('tenant: thiếu level → 400 99400', async ({ app }) => {
      // D4 [Kỹ thuật] — body `{ level }` bắt buộc; kiểm trước khi tìm tenant nên dùng Id ngẫu nhiên, không đổi dữ liệu
      const platform = app.as(await app.auth.loginPlatform());
      const response = await app.catalog.attemptSetTenantLock(platform, unknownGuid(), {});
      expectApiError(response, 400, BaseErrorCode.BadRequest);
    });

    test('tenant: level sai → 400 99400', async ({ app }) => {
      // D4 [Kỹ thuật] — chỉ nhận "none" | "write" | "readWrite"
      const platform = app.as(await app.auth.loginPlatform());
      const response = await app.catalog.attemptSetTenantLock(platform, unknownGuid(), { level: 'khoa-het' });
      expectApiError(response, 400, BaseErrorCode.BadRequest);
    });

    test('org: thiếu level → 400 99400', async ({ app }) => {
      // D4 [Kỹ thuật]
      const platform = app.as(await app.auth.loginPlatform());
      const response = await app.catalog.attemptSetOrgLock(platform, unknownGuid(), {});
      expectApiError(response, 400, BaseErrorCode.BadRequest);
    });
  });

  test.describe('với tenant/org tự tạo', () => {
    test.beforeAll(async ({ playwright }) => {
      // D3 — tạo bằng phiên Platform: tenant gốc rồi org trong tenant đó; ghi id ngay sau mỗi POST thành công để afterAll
      // còn khoá được dù bước sau fail. Admin ban đầu của org giữ lại làm user App để đăng nhập trong các case khoá.
      if (!envReady()) return;
      await withStandaloneApp(playwright, async (app) => {
        const platform = app.as(await app.auth.loginPlatform());

        const tenantCode = newCatalogCode();
        const tenantData = await app.catalog.createTenant(platform, {
          code: tenantCode,
          name: `Autotest tenant khoá ${tenantCode}`,
          parentId: null,
          initialAdmin: newCatalogAdmin(),
        });
        created.tenantId = createdTenantId(tenantData);
        if (!created.tenantId) throw new Error('POST /platform/tenants không trả id tenant');

        const orgCode = newCatalogCode();
        const orgAdmin = newCatalogAdmin();
        const orgData = await app.catalog.createOrg(platform, {
          tenantId: created.tenantId,
          code: orgCode,
          name: `Autotest org khoá ${orgCode}`,
          parentId: null,
          initialAdmin: orgAdmin,
        });
        created.orgId = createdOrgId(orgData);
        if (!created.orgId) throw new Error('POST /platform/orgs không trả id org');

        // Ném "host chưa đăng ký IPlatformCatalogAdminProvisioner" khi response thiếu initialAdmin — không có user App để khoá.
        requireProvisionedOrg(orgData);
        created.orgAdmin = orgAdmin;
      });
    });

    test.afterAll(async ({ playwright }) => {
      // Dọn: không có API xoá tenant/org (D4) → khoá đọc-ghi tenant vừa tạo; org bị khoá theo (effectiveLockLevel).
      // Khoá lỗi thì chỉ cảnh báo để người chạy khoá tay trên Platform (mã tenant bắt đầu bằng "at-").
      if (!created.tenantId) return;
      if (!envReady()) return;
      const tenantId = created.tenantId;
      await withStandaloneApp(playwright, async (app) => {
        try {
          const platform = app.as(await app.auth.loginPlatform());
          const locked = await app.catalog.setTenantLock(platform, tenantId, 'readWrite');
          if (locked.lockLevel !== 'readWrite') {
            console.error(`[lock] tenant ${tenantId} chưa khoá readWrite (lockLevel=${locked.lockLevel}) — khoá tay.`);
          }
        } catch (error) {
          console.error(`[lock] KHÔNG khoá được tenant ${tenantId} vừa tạo — khoá tay trên Platform.`, error);
        }
      });
    });

    test('mức khoá ban đầu: admin org vừa tạo đăng nhập bình thường, không chỉ đọc', async ({ app }) => {
      // D4 — "Không khoá: dùng bình thường"; tiền đề cho các case sau
      const { tenantId, orgId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      const orgs = await app.catalog.listPlatformOrgs(platform, tenantId);
      const org = orgs.find((row) => sameGuid(row.id, orgId));
      expect(org, 'org vừa tạo không thuộc tenant vừa tạo').toBeTruthy();
      expect(org?.effectiveLockLevel).toBe('none');
      const session = await app.auth.loginApp(lockUser());
      expect(isReadOnlySession(session)).toBe(false);
    });

    test('tenant khoá ghi: đăng nhập được, chỉ đọc (PUT 97004, GET 200); lan xuống org', async ({ app }) => {
      // D4 / T9 — khoá ghi → access_mode=readonly; khoá tenant lan xuống mọi org của nó
      const { tenantId, orgId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      await app.catalog.withTenantLock(platform, tenantId, 'write', async (tenant) => {
        expect(tenant.lockLevel).toBe('write');
        expect(tenant.effectiveLockLevel).toBe('write');

        const orgs = await app.catalog.listPlatformOrgs(platform, tenantId);
        const org = orgs.find((row) => sameGuid(row.id, orgId));
        expect(org, 'org vừa tạo không thuộc tenant vừa tạo').toBeTruthy();
        expect(org?.lockLevel).toBe('none');
        expect(org?.effectiveLockLevel).toBe('write');

        await expectReadOnlyAccess(app);
      });
    });

    test('tenant khoá đọc-ghi: đăng nhập → 403 98014; tài khoản Platform không ảnh hưởng', async ({ app }) => {
      // D4 / T9 — kiểm khoá sau khi mật khẩu đúng; Platform không bị khoá
      const { tenantId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      await app.catalog.withTenantLock(platform, tenantId, 'readWrite', async () => {
        const response = await app.auth.attemptLoginApp(lockUser());
        expectApiError(response, 403, AccountErrorCode.TenantLocked);

        const platformAgain = app.as(await app.auth.loginPlatform());
        expectApiOk(await app.catalog.probePlatformTenants(platformAgain));
      });
    });

    test('org khoá ghi: đăng nhập được, chỉ đọc (PUT 97004, GET 200)', async ({ app }) => {
      // D4 / T9 — khoá org
      const { orgId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      await app.catalog.withOrgLock(platform, orgId, 'write', async (org) => {
        expect(org.lockLevel).toBe('write');
        expect(org.effectiveLockLevel).toBe('write');
        await expectReadOnlyAccess(app);
      });
    });

    test('org khoá đọc-ghi: đăng nhập → 403 98015', async ({ app }) => {
      // D4 / T9
      const { orgId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      await app.catalog.withOrgLock(platform, orgId, 'readWrite', async () => {
        const response = await app.auth.attemptLoginApp(lockUser());
        expectApiError(response, 403, AccountErrorCode.OrgLocked);
      });
    });

    test('mở khoá: đăng nhập lại bình thường, không chỉ đọc', async ({ app }) => {
      // D4 — mở khoá cha thì con trở về mức riêng; hiệu lực ở lần đăng nhập kế tiếp
      const { tenantId, orgId } = requireCreated();
      const platform = app.as(await app.auth.loginPlatform());
      const orgs = await app.catalog.listPlatformOrgs(platform, tenantId);
      const org = orgs.find((row) => sameGuid(row.id, orgId));
      expect(org?.effectiveLockLevel).toBe('none');

      const session = await app.auth.loginApp(lockUser());
      expect(isReadOnlySession(session)).toBe(false);
    });
  });
});
