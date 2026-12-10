/**
 * Smoke UI — quản trị tenant tạo / sửa / khoá Org qua trình duyệt thật (ORG-AC-026, 029, 031, 032).
 * ADR realm-scope-lock D3; route mới `/app/orgs` (mount cùng session này — xem Sample/clients/web).
 *
 * Phần nghiệp vụ chi tiết (negative, cross-tenant, mã lỗi cụ thể) đã có ở autotest API
 * (`tests/api/app-org-admin.spec.ts`) — spec này chỉ xác nhận UI thật gọi đúng luồng: bấm nút →
 * dialog → submit → bảng cập nhật, không lặp lại toàn bộ ma trận AC.
 *
 * Dữ liệu: dùng tài khoản/tenant/org từ env APP_* (giống các spec UI khác, vd. two-sites.spec.ts) —
 * không tự tạo tenant mới bằng Playwright UI (quá chậm cho smoke). Mã Org dùng tiền tố `ui-` + timestamp
 * để không đụng dữ liệu Org khác đã có trong tenant env.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { ENV_GROUPS } from '../../config/env';

function uiOrgCode(): string {
  return `ui-${Date.now().toString(36)}`;
}

test.describe('Quản trị tenant tạo / sửa / khoá Org qua UI @ui @app-org-admin', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.app);

  test('tạo → sửa tên → khoá ghi → mở khoá, qua UI thật @smoke', async ({ web }) => {
    await web.loginApp();
    const orgList = await web.app.openOrgs();

    const code = uiOrgCode();
    const name = `UI smoke ${code}`;

    await test.step('ORG-AC-026 — tạo Org qua dialog', async () => {
      await orgList.createOrg({
        code,
        name,
        adminUsername: `admin-${code}`,
        adminPassword: 'P@ssw0rd1',
      });
      await orgList.expectRowVisible(code);
    });

    await test.step('ORG-AC-029 — sửa tên qua dialog (mã không đổi được, codeReadOnly)', async () => {
      const renamed = `${name} (đã sửa)`;
      await orgList.editName(code, renamed);
      // Scope theo mã (không đổi) — tên vừa sửa phải nằm trong đúng dòng đó, không phải dòng khác.
      await orgList.expectRowContains(code, renamed);
    });

    await test.step('ORG-AC-031 — khoá ghi qua ConfirmDialog, badge cập nhật đúng dòng', async () => {
      await orgList.changeLock(code, 'write');
      await orgList.expectRowContains(code, 'Chỉ đọc');
    });

    await test.step('ORG-AC-032 — mở khoá qua ConfirmDialog, badge đúng dòng trở về Không khoá', async () => {
      await orgList.changeLock(code, 'none');
      await orgList.expectRowContains(code, 'Không khoá');
    });
  });
});
