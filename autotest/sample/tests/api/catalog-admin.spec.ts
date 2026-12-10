/**
 * Tạo tenant / org kèm admin ban đầu — ADR realm-scope-lock D3 (§5.3), DEC-ARC-009
 * (docs/04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md):
 * - `POST /platform/tenants`, `POST /platform/orgs` bắt buộc `initialAdmin` (thiếu → 400 98408 / 98308);
 * - host có `IPlatformCatalogAdminProvisioner` (Sample đăng ký `PlatformCatalogAdminProvisioner`) → `data.{tenant|org}` + `data.initialAdmin`;
 * - admin org vừa tạo đăng nhập App với X-Tenant-Id = tenant mới, X-Org-Id = org mới → 200, token `org_id` = org mới.
 * Tạo dữ liệu thật (mã / tài khoản tiền tố `at-`) → chạy tuần tự. Không có API xoá (D4) nên `afterAll` khoá tenant vừa tạo
 * ở mức `readWrite`: khoá lan xuống org, admin không đăng nhập được nữa — không để rác tài khoản đăng nhập.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { withStandaloneApp } from '../../drivers/playwright/fixtures/standalone-app';
import { expectApiError } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS, loadEnv, missingEnv } from '../../config/env';
import { OrgErrorCode, TenantErrorCode } from '../../integrations/contracts/error-codes';
import type { CatalogAdminAccountInput } from '../../integrations/contracts/models';
import {
  createdOrgId,
  createdTenantId,
  requireProvisionedOrg,
  requireProvisionedTenant,
} from '../../application/catalog/provision.workflow';
import { orgIdClaim, realmClaim } from '../../application/authentication/session';
import { newCatalogAdmin, newCatalogCode, sameGuid, unknownGuid } from '../../application/test-data/ids';

/** Trạng thái chia sẻ giữa các case tuần tự; `afterAll` chỉ khoá tenant đã ghi ở đây. */
const created: {
  tenantId?: string;
  orgId?: string;
  orgAdmin?: CatalogAdminAccountInput;
} = {};

test.describe('Tạo tenant / org kèm admin ban đầu @api @catalog', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.platform);

  test.afterAll(async ({ playwright }) => {
    // Dọn: không có API xoá tenant/org (D4) → khoá đọc-ghi tenant vừa tạo; org con bị khoá theo (effectiveLockLevel).
    // Khoá lỗi thì chỉ cảnh báo để người chạy khoá tay trên Platform (mã tenant bắt đầu bằng "at-").
    if (!created.tenantId) return;
    if (missingEnv(loadEnv(), ENV_GROUPS.platform).length) return;
    const tenantId = created.tenantId;
    await withStandaloneApp(playwright, async (app) => {
      try {
        const platform = app.as(await app.auth.loginPlatform());
        const locked = await app.catalog.setTenantLock(platform, tenantId, 'readWrite');
        if (locked.lockLevel !== 'readWrite') {
          console.error(`[catalog] tenant ${tenantId} chưa khoá readWrite (lockLevel=${locked.lockLevel}) — khoá tay.`);
        }
      } catch (error) {
        console.error(`[catalog] KHÔNG khoá được tenant ${tenantId} vừa tạo — khoá tay trên Platform.`, error);
      }
    });
  });

  test('POST /platform/tenants thiếu initialAdmin → 400 98408 (không tạo tenant)', async ({ app }) => {
    // D3 [Kỹ thuật] — TenantRequestGuard.RequireInitialAdmin chạy trước CreateAsync
    const platform = app.as(await app.auth.loginPlatform());
    const response = await app.catalog.attemptCreateTenant(platform, {
      code: newCatalogCode(),
      name: 'Autotest tenant thiếu admin',
      parentId: null,
    });
    expectApiError(response, 400, TenantErrorCode.InitialAdminRequired);
  });

  test('POST /platform/orgs thiếu initialAdmin → 400 98308 (không tạo org)', async ({ app }) => {
    // D3 [Kỹ thuật] — OrgRequestGuard.RequireInitialAdmin chạy trước khi tra tenant → dùng tenantId ngẫu nhiên
    const platform = app.as(await app.auth.loginPlatform());
    const response = await app.catalog.attemptCreateOrg(platform, {
      tenantId: unknownGuid(),
      code: newCatalogCode(),
      name: 'Autotest org thiếu admin',
      parentId: null,
    });
    expectApiError(response, 400, OrgErrorCode.InitialAdminRequired);
  });

  test('tạo tenant kèm initialAdmin → data.tenant.id + data.initialAdmin.username', async ({ app }) => {
    // D3 / DEC-ARC-009 — host tạo TENANT_ADMIN gán tenant
    const platform = app.as(await app.auth.loginPlatform());
    const admin = newCatalogAdmin();
    const code = newCatalogCode();
    const data = await app.catalog.createTenant(platform, {
      code,
      name: `Autotest tenant ${code}`,
      parentId: null,
      initialAdmin: admin,
    });
    created.tenantId = createdTenantId(data); // ghi trước để afterAll còn khoá được dù assert dưới fail

    const { tenant, initialAdmin } = requireProvisionedTenant(data);
    expect(tenant.id).toBeTruthy();
    expect(tenant.code).toBe(code);
    expect(tenant.parentId ?? null).toBeNull();
    expect(tenant.lockLevel).toBe('none');
    expect(initialAdmin.username.toLowerCase()).toBe(admin.username.toLowerCase());
    expect(initialAdmin.userId).toBeTruthy();
  });

  test('tạo org trong tenant mới kèm initialAdmin → data.org.id + data.initialAdmin.username', async ({ app }) => {
    // D3 / DEC-ARC-009 — host tạo ORG_ADMIN gán tenant + org; `tenantId` chỉ trong body
    expect(created.tenantId, 'chưa có tenant từ case trước').toBeTruthy();
    const tenantId = created.tenantId!;
    const platform = app.as(await app.auth.loginPlatform());
    const admin = newCatalogAdmin();
    const code = newCatalogCode();
    const data = await app.catalog.createOrg(platform, {
      tenantId,
      code,
      name: `Autotest org ${code}`,
      parentId: null,
      initialAdmin: admin,
    });
    created.orgId = createdOrgId(data);

    const { org, initialAdmin } = requireProvisionedOrg(data);
    expect(org.id).toBeTruthy();
    expect(sameGuid(org.tenantId, tenantId)).toBe(true);
    expect(org.code).toBe(code);
    expect(org.effectiveLockLevel).toBe('none');
    expect(initialAdmin.username.toLowerCase()).toBe(admin.username.toLowerCase());
    created.orgAdmin = admin;
  });

  test('admin org vừa tạo đăng nhập App (tenant mới + org mới) → 200, org_id = org mới', async ({ app }) => {
    // D2 + D3 — tài khoản host tạo dùng được ngay; token mang realm=app, org_id của org mới
    expect(created.tenantId && created.orgId && created.orgAdmin, 'chưa có tenant/org/admin từ case trước').toBeTruthy();
    const session = await app.auth.loginApp({
      userName: created.orgAdmin!.username,
      password: created.orgAdmin!.password,
      tenantId: created.tenantId!,
      orgId: created.orgId!,
    });
    expect(realmClaim(session)).toBe('app');
    expect(sameGuid(session.tenantId, created.tenantId!)).toBe(true);
    expect(sameGuid(session.orgId, created.orgId!)).toBe(true);
    expect(sameGuid(orgIdClaim(session), created.orgId!), 'claim org_id không phải org mới').toBe(true);
  });
});
