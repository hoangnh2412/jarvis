import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope, SettingGroup } from '../contracts/models';

export const APP_SETTING_GROUPS_PATH = '/api/v1/settings/groups';

/** Settings của tenant — API vùng App, chỉ phiên App gọi được (ADR realm-scope-lock D1, D6). */
export class AppSettingsApiClient extends ApiClient {
  async getGroups(headers?: Record<string, string>): Promise<SettingGroup[]> {
    const body = await this.get<JarvisEnvelope<SettingGroup[]>>(APP_SETTING_GROUPS_PATH, { headers });
    return body?.data ?? [];
  }

  getGroupsRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
    return this.requestRaw<JarvisEnvelope<SettingGroup[]>>('GET', APP_SETTING_GROUPS_PATH, { headers });
  }
}
