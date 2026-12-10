import { Page } from '@jarvis/autotest';
import type { SampleBrowserDriver } from '../ports/SampleBrowserDriver';

/** Page object của sample: dùng port mở rộng `SampleBrowserDriver`. */
export abstract class SamplePage extends Page {
  constructor(protected readonly driver: SampleBrowserDriver) {
    super(driver);
  }
}
