/**
 * Chuyển sang tenant con (TH2) giữ quyền tenant gốc — ADR realm-scope-lock D2.1 (§5.2) + D3 (§5.3), DEC-ARC-009 / T14
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - tài khoản tenant cha gửi X-Tenant-Id / X-Org-Id của tenant con → thấy dữ liệu của CON (org-profile trả org con);
 * - quyền đọc từ tenant gốc của tài khoản (claim tenant trong token) → API ghi vẫn 200, không 403;
 * - `/app/tenants` có tenant con; `/app/orgs` (không đổi phạm vi) có org của tenant con kèm `tenantId` (SubtreeOrgTenantVisibility).
 * Dữ liệu: spec TỰ TẠO (như `@catalog`) bằng phiên PLATFORM_* — tenant con mã `at-…` với `parentId = APP_TENANT_ID` và một org
 * trong tenant con đó (đều kèm `initialAdmin` ngẫu nhiên vì backend bắt buộc, D3). Không có API xoá (D4) nên `afterAll` khoá
 * tenant con ở mức `readWrite` (lan xuống org). PUT đổi dữ liệu chung của org con → chạy tuần tự, trả nguyên trạng `core` khi xong.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { withStandaloneApp } from '../../drivers/playwright/fixtures/standalone-app';
import { expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS, loadEnv, missingEnv } from '../../config/env';
import type { CallerOptions } from '../../composition/bootstrap';
import { createdOrgId, createdTenantId } from '../../application/catalog/provision.workflow';
import { newCatalogAdmin, newCatalogCode, sameGuid } from '../../application/test-data/ids';

/** Tenant con + org con do `beforeAll` tạo; `afterAll` chỉ khoá tenant đã ghi ở đây. */
const created: { tenantId?: string; orgId?: string } = {};

/** Caller mang header phạm vi của tenant con vừa tạo trên mọi request (TH2). */
function childScope(): CallerOptions {
  return { scope: { tenantId: requireCreated().tenantId, orgId: requireCreated().orgId } };
}

function requireCreated(): { tenantId: string; orgId: string } {
  if (!created.tenantId || !created.orgId) {
    throw new Error('beforeAll chưa tạo được tenant con / org con (xem lỗi ở hook)');
  }
  return { tenantId: created.tenantId, orgId: created.orgId };
}

function envReady(): boolean {
  return missingEnv(loadEnv(), [...ENV_GROUPS.platform, ...ENV_GROUPS.app]).length === 0;
}

test.describe('Chuyển sang tenant con giữ quyền tenant gốc @api @child-tenant', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.platform, ENV_GROUPS.app);

  test.beforeAll(async ({ playwright }) => {
    // D3 — tạo bằng phiên Platform: tenant con dưới APP_TENANT_ID rồi org trong tenant con; ghi id ngay sau mỗi POST
    // thành công để afterAll còn khoá được dù bước sau fail.
    if (!envReady()) return;
    const env = loadEnv();
    await withStandaloneApp(playwright, async (app) => {
      const platform = app.as(await app.auth.loginPlatform());

      const tenantCode = newCatalogCode();
      const tenantData = await app.catalog.createTenant(platform, {
        code: tenantCode,
        name: `Autotest tenant con ${tenantCode}`,
        parentId: env.appTenantId,
        initialAdmin: newCatalogAdmin(),
      });
      created.tenantId = createdTenantId(tenantData);
      if (!created.tenantId) throw new Error('POST /platform/tenants không trả id tenant con');

      const orgCode = newCatalogCode();
      const orgData = await app.catalog.createOrg(platform, {
        tenantId: created.tenantId,
        code: orgCode,
        name: `Autotest org tenant con ${orgCode}`,
        parentId: null,
        initialAdmin: newCatalogAdmin(),
      });
      created.orgId = createdOrgId(orgData);
      if (!created.orgId) throw new Error('POST /platform/orgs không trả id org con');
    });
  });

  test.afterAll(async ({ playwright }) => {
    // Dọn: không có API xoá tenant/org (D4) → khoá đọc-ghi tenant con vừa tạo; org con bị khoá theo (effectiveLockLevel).
    // Khoá lỗi thì chỉ cảnh báo để người chạy khoá tay trên Platform (mã tenant bắt đầu bằng "at-").
    if (!created.tenantId) return;
    if (!envReady()) return;
    const tenantId = created.tenantId;
    await withStandaloneApp(playwright, async (app) => {
      try {
        const platform = app.as(await app.auth.loginPlatform());
        const locked = await app.catalog.setTenantLock(platform, tenantId, 'readWrite');
        if (locked.lockLevel !== 'readWrite') {
          console.error(`[child-tenant] tenant con ${tenantId} chưa khoá readWrite (lockLevel=${locked.lockLevel}) — khoá tay.`);
        }
      } catch (error) {
        console.error(`[child-tenant] KHÔNG khoá được tenant con ${tenantId} vừa tạo — khoá tay trên Platform.`, error);
      }
    });
  });

  test('GET /app/org-profile với phạm vi tenant con → 200, org.id = org con vừa tạo', async ({ app }) => {
    // D2.1 — "Thấy dữ liệu của ai? Của Chi nhánh B": chủ hồ sơ = org của phạm vi request, không phải org trong token
    const { orgId } = requireCreated();
    const session = await app.auth.loginApp();
    const response = await app.orgProfile.probeGet(app.as(session, childScope()));
    expectApiOk(response);
    const profile = response.body?.data;
    expect(profile, 'GET /app/org-profile không có data').toBeTruthy();
    expect(sameGuid(profile?.org.id, orgId), `org.id=${profile?.org.id} ≠ org con ${orgId}`).toBe(true);
    expect(sameGuid(profile?.org.id, session.orgId), 'org trả về vẫn là org của phiên — header tenant con bị bỏ qua?').toBe(
      false,
    );
  });

  test('PUT /app/org-profile ở tenant con → 200 (quyền theo tenant gốc, không 403); trả nguyên trạng', async ({ app }) => {
    // D2.1 / T14 — "Được làm gì? Theo vai trò ở Công ty A": tài khoản chỉ tồn tại ở tenant gốc, tenant con không cấp vai trò riêng
    const { orgId } = requireCreated();
    const caller = app.as(await app.auth.loginApp(), childScope());
    const original = await app.orgProfile.get(caller);
    try {
      const response = await app.orgProfile.probeSave(caller, { core: original.core });
      expectApiOk(response);
      expect(sameGuid(response.body?.data?.org.id, orgId)).toBe(true);
    } finally {
      // Khôi phục nguyên trạng best-effort (raw, không ném) — không che lỗi assert ở trên.
      await app.orgProfile.probeSave(caller, { core: original.core });
    }
  });

  test('/app/tenants có tenant con vừa tạo (cây tenant của phiên)', async ({ app }) => {
    // D3 — App đọc tenant trong cây của phiên: tenant gốc + tenant con
    const { tenantId } = requireCreated();
    const session = await app.auth.loginApp();
    const tenants = await app.catalog.listAppTenants(app.as(session));
    expect(tenants.some((tenant) => sameGuid(tenant.id, session.tenantId))).toBe(true);
    expect(
      tenants.some((tenant) => sameGuid(tenant.id, tenantId)),
      `tenant con ${tenantId} không có trong /app/tenants (${tenants.map((tenant) => tenant.id).join(', ')})`,
    ).toBe(true);
  });

  test('/app/orgs (không đổi phạm vi) có org con với tenantId = tenant con vừa tạo', async ({ app }) => {
    // D2.1 / D3 — SubtreeOrgTenantVisibility: org của tenant con lộ trong danh sách, mỗi dòng kèm tenantId
    const { tenantId, orgId } = requireCreated();
    const session = await app.auth.loginApp();
    const response = await app.catalog.probeAppOrgs(app.as(session));
    expectApiOk(response);
    const orgs = response.body?.data ?? [];
    expect(orgs.some((org) => sameGuid(org.id, session.orgId)), 'thiếu org của phiên').toBe(true);
    const childOrg = orgs.find((org) => sameGuid(org.id, orgId));
    expect(childOrg, `org con ${orgId} không có trong /app/orgs — host chưa đăng ký SubtreeOrgTenantVisibility?`).toBeTruthy();
    expect(sameGuid(childOrg?.tenantId, tenantId), `tenantId=${childOrg?.tenantId} ≠ tenant con ${tenantId}`).toBe(true);
  });
});
