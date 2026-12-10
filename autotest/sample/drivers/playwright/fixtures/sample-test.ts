import { test as base } from '@playwright/test';
import { createPlaywrightTransport } from '@jarvis/autotest.playwright';
import { loadEnv, type SampleEnv } from '../../../config/env';
import { bootstrap, type SampleApp } from '../../../composition/bootstrap';
import { bootstrapWeb, type SampleWeb } from '../../../composition/bootstrap-web';
import { createSamplePlaywrightBrowserDriver } from '../SamplePlaywrightBrowserDriver';

/**
 * Fixture sample:
 * - `app`: facade API — chỉ dùng `request`, không mở trình duyệt (spec API chạy được khi chưa cài chromium).
 * - `web`: facade UI — dùng `page`.
 */
export const test = base.extend<{ env: SampleEnv; app: SampleApp; web: SampleWeb }>({
  env: async ({}, use) => {
    await use(loadEnv());
  },
  app: async ({ request, env }, use) => {
    await use(bootstrap(createPlaywrightTransport(request), env));
  },
  web: async ({ page, env }, use) => {
    await use(bootstrapWeb(createSamplePlaywrightBrowserDriver(page), env));
  },
});

export { expect } from '@playwright/test';
