import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope, SettingGroup, SettingFormItem } from '../contracts/models';

export const ORG_SETTING_GROUPS_PATH = '/api/v1/org/settings/groups';
export const ORG_SETTING_FORM_PATH = '/api/v1/org/settings/form';

/** Settings riêng Org — API vùng App, cần phiên App có org_id (SET-UC-005). */
export class OrgSettingsApiClient extends ApiClient {
  async getGroups(headers?: Record<string, string>): Promise<SettingGroup[]> {
    const body = await this.get<JarvisEnvelope<SettingGroup[]>>(ORG_SETTING_GROUPS_PATH, { headers });
    return body?.data ?? [];
  }

  getGroupsRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
    return this.requestRaw<JarvisEnvelope<SettingGroup[]>>('GET', ORG_SETTING_GROUPS_PATH, { headers });
  }

  async getForm(group: string, headers?: Record<string, string>): Promise<SettingFormItem[]> {
    const body = await this.get<JarvisEnvelope<SettingFormItem[]>>(
      `${ORG_SETTING_FORM_PATH}?group=${encodeURIComponent(group)}`,
      { headers },
    );
    return body?.data ?? [];
  }

  getFormRaw(group: string, headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<SettingFormItem[]>>> {
    return this.requestRaw<JarvisEnvelope<SettingFormItem[]>>(
      'GET',
      `${ORG_SETTING_FORM_PATH}?group=${encodeURIComponent(group)}`,
      { headers },
    );
  }

  async saveGroup(group: string, values: Record<string, string>): Promise<unknown> {
    return this.put(`/api/v1/org/settings/group/${encodeURIComponent(group)}`, {
      body: { values },
    });
  }

  saveGroupRaw(group: string, values: Record<string, string>): Promise<RawApiResponse<unknown>> {
    return this.requestRaw('PUT', `/api/v1/org/settings/group/${encodeURIComponent(group)}`, {
      body: { values },
    });
  }
}
