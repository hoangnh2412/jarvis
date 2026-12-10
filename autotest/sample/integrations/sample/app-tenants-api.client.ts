import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { AppTenant, JarvisEnvelope } from '../contracts/models';

export const APP_TENANTS_PATH = '/api/v1/app/tenants';

/** Đọc tenant cho site App — chỉ cây của tenant đang làm việc, không có connection string (ADR realm-scope-lock D3). */
export class AppTenantsApiClient extends ApiClient {
  async list(headers?: Record<string, string>): Promise<AppTenant[]> {
    const body = await this.get<JarvisEnvelope<AppTenant[]>>(APP_TENANTS_PATH, { headers });
    return body?.data ?? [];
  }

  listRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<AppTenant[]>>> {
    return this.requestRaw<JarvisEnvelope<AppTenant[]>>('GET', APP_TENANTS_PATH, { headers });
  }
}
