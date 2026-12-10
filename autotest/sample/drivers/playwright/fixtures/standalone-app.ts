import type { PlaywrightWorkerArgs } from '@playwright/test';
import { createPlaywrightTransport } from '@jarvis/autotest.playwright';
import { loadEnv } from '../../../config/env';
import { bootstrap, type SampleApp } from '../../../composition/bootstrap';

/**
 * Facade API ngoài phạm vi một test (vd. `afterAll` dọn dữ liệu) — `app` fixture là test-scoped nên không dùng được ở hook worker.
 */
export async function withStandaloneApp<T>(
  playwright: PlaywrightWorkerArgs['playwright'],
  run: (app: SampleApp) => Promise<T>,
): Promise<T> {
  const request = await playwright.request.newContext();
  try {
    return await run(bootstrap(createPlaywrightTransport(request), loadEnv()));
  } finally {
    await request.dispose();
  }
}
