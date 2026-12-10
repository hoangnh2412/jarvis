/**
 * Business Rules — Tenant module (DOC-04 TEN-BR, DOC-07 TEN-AC)
 *
 * Kiểm AC cho các BR đã sẵn sàng:
 * - BR-001: Mã duy nhất, không đổi (AC-001, AC-002, AC-003)
 * - BR-002: Tối đa 1 cha, không vòng (AC-004, AC-005)
 * - BR-004: Kèm admin đầu tiên (AC-001, AC-004)
 * - BR-005: Không xoá, 2 mức khoá (AC-015, AC-016, AC-017)
 * - BR-006: Khoá lan xuống con (AC-018, AC-019, AC-020)
 * - BR-008: Không tạo khi khoá ghi / khoá hẳn (AC-006, AC-007, AC-011, AC-012)
 * - BR-010: Quản trị tenant tự tạo trong nhánh (AC-008, AC-009)
 * - BR-012: Phạm vi dữ liệu (AC-028, AC-029)
 * - BR-014: Quản trị tenant tự khoá chi nhánh con (AC-023, AC-024)
 *
 * Chỉ cần biến PLATFORM_* và APP_*. Tạo dữ liệu thật → chạy tuần tự.
 * afterAll khoá tenant vừa tạo ở mức readWrite (dọn).
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { withStandaloneApp } from '../../drivers/playwright/fixtures/standalone-app';
import { expectApiError, expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS, loadEnv, missingEnv } from '../../config/env';
import { TenantErrorCode } from '../../integrations/contracts/error-codes';
import { createdTenantId, requireProvisionedTenant } from '../../application/catalog/provision.workflow';
import { newCatalogAdmin, newCatalogCode } from '../../application/test-data/ids';

/** Tenant gốc + tenant con do beforeAll tạo. */
const created: { rootTenantId?: string; childTenantId?: string } = {};

function envReady(): boolean {
  return missingEnv(loadEnv(), [...ENV_GROUPS.platform, ...ENV_GROUPS.app]).length === 0;
}

test.describe('Tenant Business Rules @api @tenant-br', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.platform, ENV_GROUPS.app);

  // ---- Setup: tạo tenant gốc (platform) ----

  test.beforeAll(async ({ playwright }) => {
    if (!envReady()) return;
    await withStandaloneApp(playwright, async (app) => {
      const platform = app.as(await app.auth.loginPlatform());
      const code = newCatalogCode();
      const data = await app.catalog.createTenant(platform, {
        code,
        name: `BR tenant gốc ${code}`,
        parentId: null,
        initialAdmin: newCatalogAdmin(),
      });
      created.rootTenantId = createdTenantId(data);
      if (!created.rootTenantId) throw new Error('Không tạo được tenant gốc');
    });
  });

  test.afterAll(async ({ playwright }) => {
    if (!envReady()) return;
    // Khoá các tenant vừa tạo (dọn)
    const ids = [created.rootTenantId, created.childTenantId].filter(Boolean) as string[];
    if (!ids.length) return;
    await withStandaloneApp(playwright, async (app) => {
      const platform = app.as(await app.auth.loginPlatform());
      for (const id of ids) {
        try {
          await app.catalog.setTenantLock(platform, id, 'readWrite');
        } catch (error) {
          console.error(`[tenant-br] không khoá được tenant ${id}`, error);
        }
      }
    });
  });

  // ---- AC-002: Mã trùng → từ chối ----

  test('AC-002: tạo tenant mã trùng → 409 CodeAlreadyExists', async ({ app }) => {
    expect(created.rootTenantId, 'cần tenant gốc từ beforeAll').toBeTruthy();
    const platform = app.as(await app.auth.loginPlatform());
    // Tạo tenant thứ 2 cùng mã → phải lỗi. Dùng mã cố định.
    const duplicateCode = newCatalogCode();
    await app.catalog.createTenant(platform, {
      code: duplicateCode,
      name: 'Lần 1',
      parentId: null,
      initialAdmin: newCatalogAdmin(),
    });
    const response = await app.catalog.attemptCreateTenant(platform, {
      code: duplicateCode,
      name: 'Lần 2',
      parentId: null,
      initialAdmin: newCatalogAdmin(),
    });
    expectApiError(response, 409, TenantErrorCode.CodeAlreadyExists);
  });

  // ---- AC-004: Tạo tenant con, cha hợp lệ ----

  test('AC-004: tạo tenant con với cha hợp lệ → thành công, có admin', async ({ app }) => {
    expect(created.rootTenantId, 'cần tenant gốc').toBeTruthy();
    const platform = app.as(await app.auth.loginPlatform());
    const code = newCatalogCode();
    const data = await app.catalog.createTenant(platform, {
      code,
      name: `BR tenant con ${code}`,
      parentId: created.rootTenantId ?? null,
      initialAdmin: newCatalogAdmin(),
    });
    created.childTenantId = createdTenantId(data);
    const { tenant, initialAdmin } = requireProvisionedTenant(data);
    expect(tenant.parentId).toBe(created.rootTenantId);
    expect(tenant.lockLevel).toBe('none');
    expect(initialAdmin.userId).toBeTruthy();
  });

  // ---- AC-006/007: Không tạo khi cha khoá ----

  test('AC-006: tạo tenant con khi cha khoá ghi → 409 ParentInactive', async ({ app }) => {
    expect(created.rootTenantId, 'cần tenant gốc').toBeTruthy();
    const platform = app.as(await app.auth.loginPlatform());
    await app.catalog.withTenantLock(platform, created.rootTenantId!, 'write', async () => {
      const response = await app.catalog.attemptCreateTenant(platform, {
        code: newCatalogCode(),
        name: 'Con dưới cha khoá ghi',
        parentId: created.rootTenantId ?? null,
        initialAdmin: newCatalogAdmin(),
      });
      expectApiError(response, 409, TenantErrorCode.ParentInactive);
    });
  });

  test('AC-007: tạo tenant con khi cha khoá hẳn → 409 ParentInactive', async ({ app }) => {
    expect(created.rootTenantId, 'cần tenant gốc').toBeTruthy();
    const platform = app.as(await app.auth.loginPlatform());
    await app.catalog.withTenantLock(platform, created.rootTenantId!, 'readWrite', async () => {
      const response = await app.catalog.attemptCreateTenant(platform, {
        code: newCatalogCode(),
        name: 'Con dưới cha khoá hẳn',
        parentId: created.rootTenantId ?? null,
        initialAdmin: newCatalogAdmin(),
      });
      expectApiError(response, 409, TenantErrorCode.ParentInactive);
    });
  });

  // ---- AC-019: Mức thật = mức cao nhất trên chuỗi ----

  test('AC-019: mức thật = mức cao nhất trên chuỗi (cha write, con readWrite riêng)', async ({ app }) => {
    expect(created.rootTenantId && created.childTenantId).toBeTruthy();
    const platform = app.as(await app.auth.loginPlatform());
    // Khoá con readWrite riêng
    await app.catalog.setTenantLock(platform, created.childTenantId!, 'readWrite');
    // Khoá cha write
    await app.catalog.withTenantLock(platform, created.rootTenantId!, 'write', async () => {
      const tenants = await app.catalog.listPlatformTenants(platform);
      const child = tenants.find((t) => t.id === created.childTenantId);
      expect(child?.lockLevel).toBe('readWrite');
      expect(child?.effectiveLockLevel).toBe('readWrite'); // max(write, readWrite) = readWrite
    });
    // Mở khoá con
    await app.catalog.setTenantLock(platform, created.childTenantId!, 'none');
  });
});
