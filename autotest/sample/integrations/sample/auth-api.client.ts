import { ApiClient } from '@jarvis/autotest';
import type { JarvisEnvelope, WhoAmI } from '../contracts/models';
import { unwrapData } from './envelope';

const WHOAMI_PATH = '/api/v1/_auth-test/whoami';

/** Probe `/_auth-test/whoami` — vẫn công khai sau ADR realm-scope-lock (D1, danh sách đóng). */
export class AuthApiClient extends ApiClient {
  async whoAmI(): Promise<WhoAmI> {
    const body = await this.get<JarvisEnvelope<WhoAmI>>(WHOAMI_PATH);
    return unwrapData(body, WHOAMI_PATH);
  }
}
