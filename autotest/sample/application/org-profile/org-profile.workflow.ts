import type { RawApiResponse } from '@jarvis/autotest';
import type {
  JarvisEnvelope,
  OrgProfile,
  OrgProfileSaveBody,
} from '../../integrations/contracts/models';
import type { OrgProfileApiClient } from '../../integrations/sample/org-profile-api.client';

/**
 * Hồ sơ Org đang làm việc (ADR realm-scope-lock D5 / T11): chỉ xem và sửa; lưu lần đầu tạo, sau đó cập nhật; không có POST.
 */
export function getOrgProfile(client: OrgProfileApiClient): Promise<OrgProfile> {
  return client.getProfile();
}

export function probeGetOrgProfile(client: OrgProfileApiClient): Promise<RawApiResponse<JarvisEnvelope<OrgProfile>>> {
  return client.getProfileRaw();
}

export function saveOrgProfile(client: OrgProfileApiClient, body: OrgProfileSaveBody): Promise<OrgProfile> {
  return client.saveProfile(body);
}

export function probeSaveOrgProfile(
  client: OrgProfileApiClient,
  body: OrgProfileSaveBody,
): Promise<RawApiResponse<JarvisEnvelope<OrgProfile>>> {
  return client.saveProfileRaw(body);
}

export function probeCreateOrgProfile(
  client: OrgProfileApiClient,
  body: OrgProfileSaveBody,
): Promise<RawApiResponse<unknown>> {
  return client.createProfileRaw(body);
}

/** Body lưu giữ nguyên `core` hiện có, chỉ đổi các trường truyền vào — không xoá dữ liệu người khác đã nhập. */
export function withCoreChanges(current: OrgProfile, changes: OrgProfileSaveBody['core']): OrgProfileSaveBody {
  return { core: { ...current.core, ...changes } };
}
