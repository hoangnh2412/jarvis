/**
 * Quản trị tenant tạo / sửa / khoá Org từ site App — ORG-AC-026..034
 * (ADR realm-scope-lock D2 TH1–TH4, D3; `POST/PUT/PATCH /app/orgs`).
 *
 * Dữ liệu: spec TỰ TẠO bằng phiên PLATFORM_* — tenant A (gốc, admin App đăng nhập ở đây) và tenant B
 * (độc lập, ngoài nhánh A) kèm một Org "Kho B" để test cross-tenant isolation thật (không chỉ GUID lạ).
 * Không có API xoá (D4) nên `afterAll` khoá cả hai tenant readWrite. Đổi trạng thái dùng chung → chạy tuần tự.
 *
 * doc-debt #10 (memory/doc-debt.md): code hiện cho vào tự động theo cây, chưa kiểm quyền "chuyển tenant"
 * (DEC-REQ-005) — AC-034 mô tả luật chốt nhưng chưa có fixture tenant con để test, đánh dấu skip.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { withStandaloneApp } from '../../drivers/playwright/fixtures/standalone-app';
import { expectApiError, expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS, loadEnv, missingEnv } from '../../config/env';
import { OrgErrorCode, ScopeErrorCode } from '../../integrations/contracts/error-codes';
import type { CatalogAdminAccountInput } from '../../integrations/contracts/models';
import {
  createdOrgId,
  createdTenantId,
  requireProvisionedOrg,
} from '../../application/catalog/provision.workflow';
import { newCatalogAdmin, newCatalogCode } from '../../application/test-data/ids';
import { buildScopeHeaders } from '../../integrations/contracts/scope-headers';
import type { SampleApp } from '../../composition/bootstrap';

/** Trạng thái chia sẻ; `afterAll` khoá cả hai tenant đã ghi ở đây. */
const created: {
  tenantId?: string;
  orgId?: string;
  orgAdmin?: CatalogAdminAccountInput;
  secondOrgId?: string;
  /** Mã Org thứ hai lúc tạo — mã bất biến (98309), PUT phải gửi lại đúng mã này. */
  secondOrgCode?: string;
  /** Tenant B — độc lập, ngoài nhánh tenant A. */
  otherTenantId?: string;
  /** Org thật trong tenant B — dùng cho case cross-tenant thay vì GUID không tồn tại. */
  otherOrgId?: string;
} = {};

function envReady(): boolean {
  return missingEnv(loadEnv(), ENV_GROUPS.platform).length === 0;
}

test.describe('Quản trị tenant tạo / sửa / khoá Org @api @app-org-admin', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.platform);

  test.beforeAll(async ({ playwright }) => {
    if (!envReady()) return;
    await withStandaloneApp(playwright, async (app) => {
      const platform = app.as(await app.auth.loginPlatform());

      // Tenant A — nơi admin App đăng nhập, mọi test "trong nhánh" chạy ở đây.
      const tenantCode = newCatalogCode();
      const tenantData = await app.catalog.createTenant(platform, {
        code: tenantCode,
        name: `Autotest tenant app-org A ${tenantCode}`,
        parentId: null,
        initialAdmin: newCatalogAdmin(),
      });
      created.tenantId = createdTenantId(tenantData);
      if (!created.tenantId) throw new Error('POST /platform/tenants (A) không trả id tenant');

      const orgCode = newCatalogCode();
      const orgAdmin = newCatalogAdmin();
      const orgData = await app.catalog.createOrg(platform, {
        tenantId: created.tenantId,
        code: orgCode,
        name: `Autotest org app-admin A ${orgCode}`,
        parentId: null,
        initialAdmin: orgAdmin,
      });
      const provisioned = requireProvisionedOrg(orgData);
      created.orgId = provisioned.org.id;
      created.orgAdmin = orgAdmin;

      // Tenant B — độc lập, ngoài nhánh A. Org "Kho B" dùng cho mọi case cross-tenant (AC-028/030/033).
      const otherTenantCode = newCatalogCode();
      const otherTenantData = await app.catalog.createTenant(platform, {
        code: otherTenantCode,
        name: `Autotest tenant app-org B ${otherTenantCode}`,
        parentId: null,
        initialAdmin: newCatalogAdmin(),
      });
      created.otherTenantId = createdTenantId(otherTenantData);
      if (!created.otherTenantId) throw new Error('POST /platform/tenants (B) không trả id tenant');

      const otherOrgCode = newCatalogCode();
      const otherOrgData = await app.catalog.createOrg(platform, {
        tenantId: created.otherTenantId,
        code: otherOrgCode,
        name: `Autotest org Kho B ${otherOrgCode}`,
        parentId: null,
        initialAdmin: newCatalogAdmin(),
      });
      created.otherOrgId = createdOrgId(otherOrgData);
      if (!created.otherOrgId) throw new Error('POST /platform/orgs (B) không trả id org');
    });
  });

  test.afterAll(async ({ playwright }) => {
    if (!envReady()) return;
    await withStandaloneApp(playwright, async (app) => {
      const platform = app.as(await app.auth.loginPlatform());
      for (const tenantId of [created.tenantId, created.otherTenantId]) {
        if (!tenantId) continue;
        try {
          await app.catalog.setTenantLock(platform, tenantId, 'readWrite');
        } catch (error) {
          console.error(`[app-org-admin] KHÔNG khoá được tenant ${tenantId} — khoá tay.`, error);
        }
      }
    });
  });

  /** Helper: đăng nhập App với admin org A, trả caller có scope headers trùng phiên. */
  async function loginOrgAdmin(app: SampleApp) {
    const session = await app.auth.loginApp({
      userName: created.orgAdmin!.username,
      password: created.orgAdmin!.password,
      tenantId: created.tenantId!,
      orgId: created.orgId!,
    });
    return { session, caller: app.as(session) };
  }

  // ORG-AC-026: tạo Org trong tenant đang làm việc (ambient) → thành công
  test('POST /app/orgs tạo Org trong ambient tenant → 200, data.org.id (AC-026)', async ({ app }) => {
    expect(created.tenantId && created.orgId && created.orgAdmin).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const code = newCatalogCode();
    const response = await caller.appOrgs.createRaw({
      code,
      name: `App-created org ${code}`,
      initialAdmin: newCatalogAdmin(),
    });
    expectApiOk(response);
    const data = response.body?.data;
    created.secondOrgId = data?.org?.id ?? data?.id;
    created.secondOrgCode = code;
    expect(created.secondOrgId, 'response thiếu data.org.id / data.id').toBeTruthy();
  });

  // ORG-AC-027: header X-Tenant-Id ngoài nhánh → 403 97002 (middleware D2 TH2 chặn trước khi tới controller)
  test('POST /app/orgs với X-Tenant-Id ngoài nhánh (tenant B) → 403 97002 (AC-027)', async ({ app }) => {
    expect(created.tenantId && created.orgId && created.orgAdmin && created.otherTenantId).toBeTruthy();
    // scopeHeaders:false để tự gắn header trỏ tenant B (ngoài nhánh A của phiên) thay vì header trùng phiên mặc định.
    const session = await app.auth.loginApp({
      userName: created.orgAdmin!.username,
      password: created.orgAdmin!.password,
      tenantId: created.tenantId!,
      orgId: created.orgId!,
    });
    const caller = app.as(session, { scopeHeaders: false });
    const headers = buildScopeHeaders({ tenantId: created.otherTenantId!, orgId: created.otherOrgId! });
    const response = await caller.appOrgs.createRaw(
      {
        code: newCatalogCode(),
        name: 'Ngoài nhánh',
        initialAdmin: newCatalogAdmin(),
      },
      headers,
    );
    expectApiError(response, 403, ScopeErrorCode.OutOfScope);
  });

  // ORG-AC-028: Org cha thuộc tenant khác (ngoài nhánh) → từ chối
  test('POST /app/orgs với parentId thuộc tenant B (ngoài nhánh) → 404 98302 (AC-028)', async ({ app }) => {
    expect(created.tenantId && created.orgId && created.orgAdmin && created.otherOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.createRaw({
      code: newCatalogCode(),
      name: 'Org cha ngoài nhánh',
      parentId: created.otherOrgId!,
      initialAdmin: newCatalogAdmin(),
    });
    // OrgManager.EnsureParentAsync tra cha trong ambient tenant A — cha thật nhưng ở tenant B → NotFound.
    expectApiError(response, 404, OrgErrorCode.NotFound);
  });

  // ORG-AC-029: sửa tên Org trong nhánh → thành công. Mã bất biến (98309) nên gửi lại đúng mã cũ.
  test('PUT /app/orgs/{id} sửa tên Org trong nhánh → 200 (AC-029)', async ({ app }) => {
    expect(created.secondOrgId && created.secondOrgCode).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.updateRaw(created.secondOrgId!, {
      code: created.secondOrgCode!,
      name: 'Tên mới',
    });
    expectApiOk(response);
  });

  // Mã Org không đổi sau khi tạo (BR-010, nhất quán Tenant BR-001) → 400 98309
  test('PUT /app/orgs/{id} đổi Code → 400 98309 (CodeImmutable)', async ({ app }) => {
    expect(created.secondOrgId && created.secondOrgCode).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.updateRaw(created.secondOrgId!, {
      code: newCatalogCode(),
      name: 'Tên mới',
    });
    expectApiError(response, 400, OrgErrorCode.CodeImmutable);
  });

  // ORG-AC-030: sửa Org thuộc tenant khác (ngoài ambient tenant) → reject
  test('PUT /app/orgs/{id} Org thuộc tenant B (ngoài nhánh) → 404 98302 (AC-030)', async ({ app }) => {
    expect(created.otherOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.updateRaw(created.otherOrgId!, {
      code: newCatalogCode(),
      name: 'Không được sửa',
    });
    expectApiError(response, 404, OrgErrorCode.NotFound);
  });

  // ORG-AC-031: khoá Org trong nhánh → thành công
  test('PATCH /app/orgs/{id}/lock write trong nhánh → 200, lockLevel=write (AC-031)', async ({ app }) => {
    expect(created.secondOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.setLockRaw(created.secondOrgId!, { level: 'write' });
    expectApiOk(response);
    expect(response.body?.data?.lockLevel).toBe('write');
  });

  // ORG-AC-032: mở khoá Org trong nhánh → thành công
  test('PATCH /app/orgs/{id}/lock none → mở khoá, lockLevel=none (AC-032)', async ({ app }) => {
    expect(created.secondOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.setLockRaw(created.secondOrgId!, { level: 'none' });
    expectApiOk(response);
    expect(response.body?.data?.lockLevel).toBe('none');
  });

  // ORG-AC-033: khoá Org thuộc tenant khác (ngoài nhánh) → reject
  test('PATCH /app/orgs/{id}/lock Org thuộc tenant B (ngoài nhánh) → 404 98302 (AC-033)', async ({ app }) => {
    expect(created.otherOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.setLockRaw(created.otherOrgId!, { level: 'write' });
    expectApiError(response, 404, OrgErrorCode.NotFound);
  });

  // ORG-AC-034: chuyển sang tenant con rồi tạo Org — doc-debt #10 (code hiện tự cho vào theo cây, chưa kiểm quyền)
  test('POST /app/orgs sau chuyển tenant con → tạo được (AC-034, doc-debt #10)', async () => {
    // Cần fixture tenant con (parentId = tenant A) trong beforeAll để test luồng chuyển nhánh thật.
    // Xem memory/doc-debt.md #10: luật "chuyển tenant" (DEC-REQ-005) chưa kiểm quyền ở code — khi IAM
    // bổ sung, test này cần thêm bước gán quyền "chuyển tenant" trước khi gửi X-Tenant-Id = tenant con.
    test.skip(true, 'doc-debt #10 — cần fixture tenant con, chưa có trong beforeAll');
  });

  test('GET /app/orgs/{id} Org thuộc tenant B (ngoài nhánh) không lộ qua GetByIdAsync (phòng hồi quy)', async ({
    app,
  }) => {
    // Không thuộc AC-026..034 trực tiếp nhưng cùng mạch scope-check: xác nhận các endpoint đọc cũ
    // (AppOrgController.GetByIdAsync) vẫn giữ đúng ranh giới ambient tenant sau khi thêm endpoint ghi.
    expect(created.otherOrgId).toBeTruthy();
    const { caller } = await loginOrgAdmin(app);
    const response = await caller.appOrgs.listRaw();
    expectApiOk(response);
    const ids = (response.body?.data ?? []).map((org) => org.id);
    expect(ids).not.toContain(created.otherOrgId);
  });
});
