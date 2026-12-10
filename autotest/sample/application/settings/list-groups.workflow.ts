import type { RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope, SettingFormItem, SettingGroup } from '../../integrations/contracts/models';
import type { AppSettingsApiClient } from '../../integrations/sample/settings-api.client';
import type { OrgSettingsApiClient } from '../../integrations/sample/org-settings-api.client';
import type { PlatformSettingsApiClient } from '../../integrations/sample/platform-settings-api.client';

/**
 * Nhóm cấu hình: App `/api/v1/settings/groups` (phiên App), Platform `/api/v1/platform/settings/groups` (phiên Platform),
 * Org `/api/v1/org/settings/groups` (phiên App có org_id). ADR realm-scope-lock D1 (vùng), D6 (Settings Platform riêng).
 * Bản `probe*` trả raw để assert 401/403.
 */
export function listAppSettingGroups(
  client: AppSettingsApiClient,
  headers?: Record<string, string>,
): Promise<SettingGroup[]> {
  return client.getGroups(headers);
}

export function probeAppSettingGroups(
  client: AppSettingsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
  return client.getGroupsRaw(headers);
}

export function listPlatformSettingGroups(client: PlatformSettingsApiClient): Promise<SettingGroup[]> {
  return client.getGroups();
}

export function probePlatformSettingGroups(
  client: PlatformSettingsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
  return client.getGroupsRaw(headers);
}

// --- Org Settings (SET-UC-005) ---

export function listOrgSettingGroups(client: OrgSettingsApiClient): Promise<SettingGroup[]> {
  return client.getGroups();
}

export function probeOrgSettingGroups(
  client: OrgSettingsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<SettingGroup[]>>> {
  return client.getGroupsRaw(headers);
}

export function getOrgSettingForm(
  client: OrgSettingsApiClient,
  group: string,
): Promise<SettingFormItem[]> {
  return client.getForm(group);
}

export function getOrgSettingFormRaw(
  client: OrgSettingsApiClient,
  group: string,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<SettingFormItem[]>>> {
  return client.getFormRaw(group, headers);
}

export function saveOrgSettingGroup(
  client: OrgSettingsApiClient,
  group: string,
  values: Record<string, string>,
): Promise<unknown> {
  return client.saveGroup(group, values);
}
