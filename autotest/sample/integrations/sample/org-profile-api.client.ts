import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope, OrgProfile, OrgProfileSaveBody } from '../contracts/models';
import { unwrapData } from './envelope';

export const ORG_PROFILE_PATH = '/api/v1/app/org-profile';

/** Hồ sơ Org đang làm việc — chỉ GET/PUT, không có tạo (ADR realm-scope-lock D5). */
export class OrgProfileApiClient extends ApiClient {
  async getProfile(headers?: Record<string, string>): Promise<OrgProfile> {
    const body = await this.get<JarvisEnvelope<OrgProfile>>(ORG_PROFILE_PATH, { headers });
    return unwrapData(body, ORG_PROFILE_PATH);
  }

  getProfileRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<OrgProfile>>> {
    return this.requestRaw<JarvisEnvelope<OrgProfile>>('GET', ORG_PROFILE_PATH, { headers });
  }

  async saveProfile(payload: OrgProfileSaveBody, headers?: Record<string, string>): Promise<OrgProfile> {
    const body = await this.put<JarvisEnvelope<OrgProfile>>(ORG_PROFILE_PATH, { body: payload, headers });
    return unwrapData(body, ORG_PROFILE_PATH);
  }

  saveProfileRaw(
    payload: OrgProfileSaveBody,
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<OrgProfile>>> {
    return this.requestRaw<JarvisEnvelope<OrgProfile>>('PUT', ORG_PROFILE_PATH, { body: payload, headers });
  }

  /** `POST` không tồn tại (D5 — không có thao tác tạo) — dùng để assert 404/405. */
  createProfileRaw(payload: OrgProfileSaveBody, headers?: Record<string, string>): Promise<RawApiResponse<unknown>> {
    return this.requestRaw<unknown>('POST', ORG_PROFILE_PATH, { body: payload, headers });
  }
}
