import { defineConfig, devices } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import { createRunId, getReportDir } from '@jarvis/autotest';

const sampleRoot = path.resolve(__dirname, '../..');
const envFile = path.join(sampleRoot, '.env');
if (fs.existsSync(envFile)) {
  const text = fs.readFileSync(envFile, 'utf8');
  for (const line of text.split('\n')) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith('#')) continue;
    const eq = trimmed.indexOf('=');
    if (eq < 1) continue;
    const key = trimmed.slice(0, eq).trim();
    const value = trimmed.slice(eq + 1).trim();
    if (!process.env[key]) {
      process.env[key] = value;
    }
  }
}

// Không thay thế bằng COMMON_API_URL hay URL mặc định — thiếu là lỗi cấu hình, báo ngay.
const baseURL = (process.env.COMMON_WEB_URL ?? '').trim();
if (!baseURL) {
  throw new Error('Thiếu biến môi trường bắt buộc: COMMON_WEB_URL (xem autotest/sample/.env.example).');
}
// Mã lần chạy luôn do autotest cấp theo timestamp (yyyyMMdd-HHmmss-xxxx) để báo cáo sắp xếp được; không nhận từ ngoài.
const runId = createRunId();
process.env.RUN_ID = runId;
const reportDir = getReportDir(runId);

export default defineConfig({
  testDir: path.join(sampleRoot, 'tests'),
  fullyParallel: false,
  workers: 1,
  timeout: 60_000,
  globalSetup: path.join(sampleRoot, 'drivers/playwright/global-setup.ts'),
  outputDir: path.join(reportDir, 'test-results'),
  // Console chỉ in dấu chấm (tiết kiệm log); chi tiết nằm ở html/json. Cần soi: thêm `--reporter=list` khi chạy.
  reporter: [
    ['dot'],
    ['html', { outputFolder: path.join(reportDir, 'playwright-report'), open: 'never' }],
    ['json', { outputFile: path.join(reportDir, 'results.json') }],
  ],
  use: {
    baseURL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
});
