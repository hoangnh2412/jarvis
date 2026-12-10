import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope, SettingGroup } from '../contracts/models';

export const PLATFORM_SETTING_GROUPS_PATH = '/api/v1/platform/settings/groups';

/** Settings của Platform trên Master — vùng Platform, cần quyền `Platform.Setting.View` (ADR realm-scope-lock D6). */
export class PlatformSettingsApiClient extends ApiClient {
  async getGroups(headers?: Record<string, string>): Promise<SettingGroup[]> {
    const body = await this.get<JarvisEnvelope<SettingGroup[]>>(PLATFORM_SETTING_GROUPS_PATH, { headers });
    return body?.data ?? [];
  }

  getGroupsRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
    return this.requestRaw<JarvisEnvelope<SettingGroup[]>>('GET', PLATFORM_SETTING_GROUPS_PATH, { headers });
  }
}
