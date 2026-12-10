/**
 * E2E test module NUM — Numbering API (NUM-TC-001..214)
 *
 * Template CRUD + Next + Counter + History.
 * Chạy tuần tự: tạo template → cấp số → kiểm history → soft delete.
 * Dữ liệu tạo thật (prefix `at-num-`); afterAll vô hiệu hoá template.
 */
import { test, expect } from '../../drivers/playwright/fixtures/sample-test'
import { skipUnlessEnv } from '../../drivers/playwright/fixtures/env-guard'
import { ENV_GROUPS } from '../../config/env'

const PREFIX = 'at-num-'
const unique = () => `${PREFIX}${Date.now().toString(36)}`

/** State chia sẻ tuần tự */
const state: {
  templateId?: string
  templateKey?: string
  counter?: number
  historyId?: number
} = {}

test.describe('Numbering API @api @numbering', () => {
  test.describe.configure({ mode: 'serial' })
  skipUnlessEnv(ENV_GROUPS.app)

  // ── Template CRUD ─────────────────────────────────────────

  test('NUM-TC-001: Tạo template thành công', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    state.templateKey = unique().toUpperCase()

    const result = await session.numbering.createTemplate({
      key: state.templateKey,
      format: `TEST-{YYYY}-{SEQ:5}`,
      resetCycle: 'yearly',
      step: 1,
      historyEnabled: true,
      description: 'Autotest numbering template',
    })

    expect(result.key).toBe(state.templateKey)
    expect(result.isActive).toBe(true)
    expect(result.historyEnabled).toBe(true)
    state.templateId = result.id
  })

  test('NUM-TC-002: Tạo template trùng key → 409', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const response = await session.numbering.createTemplateRaw({
      key: state.templateKey,
      format: 'DUP-{SEQ:3}',
      resetCycle: 'none',
      step: 1,
      historyEnabled: false,
      description: 'duplicate',
    })
    expect(response.status).toBeGreaterThanOrEqual(400)
  })

  test('NUM-TC-005: Danh sách template phân trang', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const result = await session.numbering.listTemplates({ page: 1, size: 10 })
    expect(result.items.length).toBeGreaterThanOrEqual(1)
    expect(result.totalCount).toBeGreaterThanOrEqual(1)

    const found = result.items.find(t => t.id === state.templateId)
    expect(found).toBeDefined()
  })

  test('NUM-TC-007: Chi tiết template + chuỗi', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const detail = await session.numbering.getTemplateDetail(state.templateId!)
    expect(detail.key).toBe(state.templateKey)
    expect(detail.sequences).toBeDefined()
    expect(Array.isArray(detail.sequences)).toBe(true)
  })

  // ── Next — cấp số ────────────────────────────────────────

  test('NUM-TC-101: Cấp số lần đầu → counter=1', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const result = await session.numbering.next({
      templateKey: state.templateKey!,
      context: { testId: 'first-call' },
    })
    expect(result.counter).toBe(1)
    expect(result.formattedValue).toContain('TEST-')
    expect(result.formattedValue).toContain('00001')
    state.counter = result.counter
  })

  test('NUM-TC-102: Cấp số lần 2 → counter=2', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const result = await session.numbering.next({
      templateKey: state.templateKey!,
      context: { testId: 'second-call' },
    })
    expect(result.counter).toBe(2)
    expect(result.formattedValue).toContain('00002')
  })

  test('NUM-TC-111: Partition riêng → counter riêng', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const resultA = await session.numbering.next({
      templateKey: state.templateKey!,
      partition: 'BRANCH-A',
    })
    const resultB = await session.numbering.next({
      templateKey: state.templateKey!,
      partition: 'BRANCH-B',
    })
    expect(resultA.counter).toBe(1)
    expect(resultB.counter).toBe(1)
    expect(resultA.partition).toBe('BRANCH-A')
    expect(resultB.partition).toBe('BRANCH-B')
  })

  // ── Counter ───────────────────────────────────────────────

  test('NUM-TC-013: Set counter ≥ hiện tại → OK', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    await session.numbering.setCounter({
      templateKey: state.templateKey!,
      value: 100,
      force: false,
    })
    // Verify
    const result = await session.numbering.next({
      templateKey: state.templateKey!,
      context: { testId: 'after-set-counter' },
    })
    expect(result.counter).toBe(101)
  })

  test('NUM-TC-014: Set counter < hiện tại, force=false → lỗi', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const response = await session.numbering.setCounterRaw({
      templateKey: state.templateKey!,
      value: 1,
      force: false,
    })
    expect(response.status).toBeGreaterThanOrEqual(400)
  })

  // ── History ───────────────────────────────────────────────

  test('NUM-TC-205: Danh sách history phân trang', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const result = await session.numbering.listHistory({
      templateId: state.templateId!,
      page: 1,
      size: 10,
    })
    expect(result.items.length).toBeGreaterThanOrEqual(1)
    expect(result.totalCount).toBeGreaterThanOrEqual(1)

    // Lưu ID cho soft delete test
    state.historyId = result.items[0].id
  })

  test('NUM-TC-207: Tra cứu history theo context', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const results = await session.numbering.searchHistory({
      templateId: state.templateId!,
      contextField: 'testId',
      contextValue: 'first-call',
    })
    expect(results.length).toBeGreaterThanOrEqual(1)
    expect(results[0].contextJson.testId).toBe('first-call')
  })

  test('NUM-TC-210: Soft delete history', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    await session.numbering.softDeleteHistory(state.historyId!)

    // Verify: search không trả row đã xoá
    const results = await session.numbering.searchHistory({
      templateId: state.templateId!,
      contextField: 'testId',
      contextValue: 'first-call',
    })
    expect(results.length).toBe(0)
  })

  // ── Toggle ────────────────────────────────────────────────

  test('NUM-TC-010: Vô hiệu hoá template', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const result = await session.numbering.toggleTemplate(state.templateId!)
    expect(result.isActive).toBe(false)
  })

  test('NUM-TC-011: Cấp số từ template vô hiệu hoá → lỗi', async ({ app }) => {
    const session = app.as(await app.auth.loginApp())
    const response = await session.numbering.nextRaw({
      templateKey: state.templateKey!,
    })
    expect(response.status).toBeGreaterThanOrEqual(400)
  })
})
