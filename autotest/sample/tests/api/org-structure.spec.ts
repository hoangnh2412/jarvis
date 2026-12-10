/**
 * Cơ cấu tổ chức — E2E API tests
 * ADR: 2026-10-17_platform_orgstructure-module.md (Accepted 2026-10-25)
 *
 * Chạy với host thật. Cần APP_* env vars (tenant + org đã có, user admin).
 * Test tạo dữ liệu rồi dọn bằng vô hiệu — không có API xoá cứng (ADR C7).
 *
 * Trace: OST-TC-001…046
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test';
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard';
import { ENV_GROUPS } from '../../config/env';
import { uniqueText } from '../../application/test-data/ids';

test.describe('Cơ cấu tổ chức @api @org-structure', () => {
  test.describe.configure({ mode: 'serial' });
  skipUnlessEnv(ENV_GROUPS.app);

  // ── FR-006: Loại đơn vị (TC-019…022) ──────────────────────

  test('CRUD loại đơn vị: tạo, liệt kê, xoá (TC-019, TC-021, TC-022)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const code = uniqueText('ut');
    const created = await app.orgStructure.createUnitType(caller, { code, name: 'Autotest type', icon: '🏢' });
    expect(created.code).toBe(code);

    const types = await app.orgStructure.listUnitTypes(caller);
    expect(types.some((t) => t.id === created.id)).toBe(true);

    await app.orgStructure.deleteUnitType(caller, created.id);
    const after = await app.orgStructure.listUnitTypes(caller);
    expect(after.some((t) => t.id === created.id)).toBe(false);
  });

  // ── FR-007: Chức danh (TC-024…027) ────────────────────────

  test('Tạo chức danh, liệt kê (TC-024, TC-027)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const code = uniqueText('jt');
    const created = await app.orgStructure.createJobTitle(caller, { code, name: 'Autotest title' });
    expect(created.code).toBe(code);

    const titles = await app.orgStructure.listJobTitles(caller);
    expect(titles.some((t) => t.id === created.id)).toBe(true);
  });

  // ── FR-011: Xem cây (TC-041, TC-042) ──────────────────────

  test('GET /units trả danh sách (TC-041)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const units = await app.orgStructure.listUnits(caller);
    expect(Array.isArray(units)).toBe(true);
  });

  // ── FR-001: Tạo đơn vị (TC-001…004) ───────────────────────

  test('Tạo đơn vị gốc và đơn vị con (TC-001, TC-002)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const rootCode = uniqueText('root');
    const root = await app.orgStructure.createUnit(caller, {
      code: rootCode,
      name: 'Autotest root',
      unitType: 'Division',
    });
    expect(root.code).toBe(rootCode);
    expect(root.parentId).toBeNull();
    expect(root.isActive).toBe(true);

    const childCode = uniqueText('child');
    const child = await app.orgStructure.createUnit(caller, {
      code: childCode,
      name: 'Autotest child',
      unitType: 'Department',
      parentId: root.id,
    });
    expect(child.parentId).toBe(root.id);
    expect(child.path).toContain(rootCode);

    // Dọn
    await app.orgStructure.setUnitActive(caller, child.id, false);
    await app.orgStructure.setUnitActive(caller, root.id, false);
  });

  // ── FR-002: Sửa đơn vị (TC-005) ──────────────────────────

  test('Sửa tên đơn vị (TC-005)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const code = uniqueText('edit');
    const unit = await app.orgStructure.createUnit(caller, { code, name: 'Before', unitType: 'Department' });

    const updated = await app.orgStructure.updateUnit(caller, unit.id, {
      code,
      name: 'After',
      unitType: 'Department',
    });
    expect(updated.name).toBe('After');

    await app.orgStructure.setUnitActive(caller, unit.id, false);
  });

  // ── FR-003: Di chuyển (TC-007, TC-008) ────────────────────

  test('Di chuyển đơn vị sang cha mới, path cập nhật (TC-007)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const a = await app.orgStructure.createUnit(caller, { code: uniqueText('a'), name: 'A', unitType: 'Division' });
    const b = await app.orgStructure.createUnit(caller, { code: uniqueText('b'), name: 'B', unitType: 'Division' });
    const c = await app.orgStructure.createUnit(caller, {
      code: uniqueText('c'),
      name: 'C',
      unitType: 'Department',
      parentId: a.id,
    });

    const moved = await app.orgStructure.moveUnit(caller, c.id, b.id);
    expect(moved.parentId).toBe(b.id);
    expect(moved.path).toContain(b.code);

    // Dọn
    await app.orgStructure.setUnitActive(caller, c.id, false);
    await app.orgStructure.setUnitActive(caller, a.id, false);
    await app.orgStructure.setUnitActive(caller, b.id, false);
  });

  // ── FR-004: Vô hiệu / kích hoạt (TC-013, TC-014) ─────────

  test('Vô hiệu đơn vị rồi kích hoạt lại (TC-013, TC-014)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const unit = await app.orgStructure.createUnit(caller, {
      code: uniqueText('act'),
      name: 'Active test',
      unitType: 'Department',
    });
    expect(unit.isActive).toBe(true);

    const inactive = await app.orgStructure.setUnitActive(caller, unit.id, false);
    expect(inactive.isActive).toBe(false);

    const active = await app.orgStructure.setUnitActive(caller, unit.id, true);
    expect(active.isActive).toBe(true);

    // Dọn
    await app.orgStructure.setUnitActive(caller, unit.id, false);
  });

  // ── FR-010: Template (TC-034, TC-038) ──────────────────────

  test('Preview mẫ​u "simple-company" trả nodes (TC-034)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const preview = await app.orgStructure.previewTemplate(caller, 'simple-company', 'Autotest Co');
    expect(preview.templateCode).toBe('simple-company');
    expect(preview.nodes.length).toBeGreaterThanOrEqual(2);
    expect(preview.nodes[0].code).toBeTruthy();
  });

  // ── FR-011: Descendants (TC-046) ──────────────────────────

  test('getDescendants trả cây con (TC-046)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const root = await app.orgStructure.createUnit(caller, {
      code: uniqueText('desc'),
      name: 'Descendants root',
      unitType: 'Division',
    });
    const child = await app.orgStructure.createUnit(caller, {
      code: uniqueText('desc-c'),
      name: 'Descendants child',
      unitType: 'Department',
      parentId: root.id,
    });

    const descendants = await app.orgStructure.getDescendants(caller, root.id);
    expect(descendants.length).toBe(1);
    expect(descendants[0].id).toBe(child.id);

    // Dọn
    await app.orgStructure.setUnitActive(caller, child.id, false);
    await app.orgStructure.setUnitActive(caller, root.id, false);
  });

  // ── Pháp nhân (TC-004 phần legal) ─────────────────────────

  test('Tạo và liệt kê pháp nhân (TC-004)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const code = uniqueText('le');
    const legal = await app.orgStructure.createLegalEntity(caller, { code, name: 'Autotest PN', taxCode: '0100100100' });
    expect(legal.code).toBe(code);
    expect(legal.isActive).toBe(true);

    const list = await app.orgStructure.listLegalEntities(caller);
    expect(list.some((l) => l.id === legal.id)).toBe(true);
  });

  // ── Thành viên summary (TC-028) ───────────────────────────

  test('listMemberSummary trả mảng (TC-028)', async ({ app }) => {
    const caller = app.as(await app.auth.loginApp());
    const summary = await app.orgStructure.listMemberSummary(caller);
    expect(Array.isArray(summary)).toBe(true);
  });
});
