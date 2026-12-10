import { ensureReportDir, writeRunMeta } from '@jarvis/autotest';
import type { FullConfig } from '@playwright/test';
import { ENV_VAR_NAMES, loadEnv } from '../../config/env';

export default async function globalSetup(_config: FullConfig): Promise<void> {
  // RUN_ID do playwright.config.ts cấp (createRunId theo timestamp) ngay trước global setup — cùng một mã cho cả lần chạy.
  const runId = (process.env.RUN_ID ?? '').trim();
  if (!runId) {
    throw new Error('Thiếu RUN_ID: playwright.config.ts phải gán trước global setup.');
  }
  ensureReportDir(runId);
  // loadEnv ném lỗi khi thiếu COMMON_* — không ghi meta với giá trị rỗng.
  const env = loadEnv();
  writeRunMeta({
    runId,
    startedAt: new Date().toISOString(),
    env: {
      [ENV_VAR_NAMES.apiUrl]: env.apiUrl,
      [ENV_VAR_NAMES.webUrl]: env.webUrl,
    },
  });
}
