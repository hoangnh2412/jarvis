/**
 * Org Settings — 3 phạm vi (SET-UC-005, SET-AC-004, SET-AC-016).
 *
 * Spec 1: Org xem/sửa cài đặt riêng (SET-UC-005)
 *   - Phiên App (tenant+org) gọi /org/settings → nhận form + lưu thành công.
 *
 * Spec 2: Kế thừa phạm vi (SET-AC-004, SET-AC-016 — SET-BR-015)
 *   - Platform đặt giá trị → Org chưa đặt → form Org nhận giá trị kế thừa từ Platform, inheritedFrom="Platform".
 *   - Org đặt giá trị riêng → form Org nhận giá trị Org, inheritedFrom=null.
 *
 * Cần: APP_* + PLATFORM_* trong .env, Sample Host đang chạy.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { expectApiOk } from '../../drivers/playwright/fixtures/api-assertions';
import { ENV_GROUPS } from '../../config/env';

test.describe('Org Settings @api @org-settings', () => {
  skipUnlessEnv(ENV_GROUPS.app, ENV_GROUPS.platform);

  test('SET-UC-005: Org xem danh sách nhóm cài đặt', async ({ app }) => {
    const session = await app.auth.loginApp();
    const caller = app.as(session);
    const response = await app.settings.probeOrgGroups(caller);
    expectApiOk(response);
    expect(Array.isArray(response.body?.data)).toBe(true);
  });

  test('SET-UC-005: Org xem form + lưu giá trị riêng', async ({ app }) => {
    const session = await app.auth.loginApp();
    const caller = app.as(session);

    // Lấy danh sách nhóm, chọn nhóm đầu tiên có ít nhất 1 mục
    const groups = await app.settings.listOrgGroups(caller);
    expect(groups.length).toBeGreaterThan(0);

    const group = groups[0];
    const form = await app.settings.getOrgForm(caller, group.name ?? '');
    expect(form.length).toBeGreaterThan(0);

    // Tìm mục không chỉ đọc, không nhạy cảm để thử lưu
    const editableItem = form.find((item) => !item.isReadOnly && !item.isEncrypted);
    if (!editableItem) {
      test.skip(true, `Nhóm "${group.name}" không có mục sửa được — bỏ qua scenario lưu.`);
      return;
    }

    const testValue = `at-org-${Date.now()}`;
    await app.settings.saveOrgGroup(caller, group.name ?? '', {
      [editableItem.key]: testValue,
    });

    // Đọc lại — verify giá trị đã đổi
    const formAfter = await app.settings.getOrgForm(caller, group.name ?? '');
    const saved = formAfter.find((item) => item.key === editableItem.key);
    expect(saved).toBeDefined();
    expect(saved?.value).toBe(testValue);
    expect(saved?.isPersisted).toBe(true);
    expect(saved?.inheritedFrom).toBeNull();
  });

  test('SET-AC-004 + SET-AC-016: Kế thừa phạm vi — Org chưa đặt nhận giá trị từ Platform/Tenant', async ({
    app,
  }) => {
    const session = await app.auth.loginApp();
    const caller = app.as(session);

    // Lấy form Org — kiểm tra mục nào có inheritedFrom
    const groups = await app.settings.listOrgGroups(caller);
    expect(groups.length).toBeGreaterThan(0);

    const group = groups[0];
    const form = await app.settings.getOrgForm(caller, group.name ?? '');
    expect(form.length).toBeGreaterThan(0);

    // Tìm mục kế thừa (isPersisted=false, có giá trị — chứng tỏ kế thừa)
    const inherited = form.find((item) => !item.isPersisted && item.value);
    if (!inherited) {
      test.skip(
        true,
        `Nhóm "${group.name}" không có mục kế thừa — Org đã đặt tất cả hoặc tất cả rỗng. Bỏ qua.`,
      );
      return;
    }

    // Mục chưa persist ở Org nhưng có giá trị → kế thừa; inheritedFrom phải khác null
    expect(inherited.inheritedFrom).toBeTruthy();
    expect(['Platform', 'Tenant']).toContain(inherited.inheritedFrom);
    expect(inherited.value).toBeTruthy();
  });
});
