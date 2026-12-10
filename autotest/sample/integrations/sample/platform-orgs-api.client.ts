import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type {
  CatalogLockBody,
  CatalogLockLevel,
  CreateOrgBody,
  CreateOrgData,
  JarvisEnvelope,
  PlatformOrg,
} from '../contracts/models';
import { unwrapData } from './envelope';

export const PLATFORM_ORGS_PATH = '/api/v1/platform/orgs';

const lockPath = (id: string) => `${PLATFORM_ORGS_PATH}/${encodeURIComponent(id)}/lock`;

/** Catalog Org trên Master — vùng Platform (ADR realm-scope-lock D1, D3, D4). `{id}` không nhận tenant. */
export class PlatformOrgsApiClient extends ApiClient {
  async list(tenantId?: string): Promise<PlatformOrg[]> {
    const body = await this.get<JarvisEnvelope<PlatformOrg[]>>(PLATFORM_ORGS_PATH, { params: { tenantId } });
    return body?.data ?? [];
  }

  listRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<PlatformOrg[]>>> {
    return this.requestRaw<JarvisEnvelope<PlatformOrg[]>>('GET', PLATFORM_ORGS_PATH, { headers });
  }

  /** `POST /platform/orgs` — `tenantId` trong body; kèm admin ban đầu (D3, DEC-ARC-009) → `{ org, initialAdmin }`. */
  async create(payload: CreateOrgBody): Promise<CreateOrgData> {
    const body = await this.post<JarvisEnvelope<CreateOrgData>>(PLATFORM_ORGS_PATH, { body: payload });
    return unwrapData(body, PLATFORM_ORGS_PATH);
  }

  /** Body tuỳ ý (kể cả thiếu `initialAdmin`) — để assert 400 98308. */
  createRaw(payload: Partial<CreateOrgBody>): Promise<RawApiResponse<JarvisEnvelope<CreateOrgData>>> {
    return this.requestRaw<JarvisEnvelope<CreateOrgData>>('POST', PLATFORM_ORGS_PATH, { body: payload });
  }

  /** `PATCH /platform/orgs/{id}/lock` body `{ level }` → descriptor mới. */
  async setLock(id: string, level: CatalogLockLevel): Promise<PlatformOrg> {
    const body = await this.patch<JarvisEnvelope<PlatformOrg>>(lockPath(id), { body: { level } });
    return unwrapData(body, lockPath(id));
  }

  /** Body tuỳ ý (kể cả thiếu / sai `level`) — để assert 400. */
  setLockRaw(id: string, body: CatalogLockBody): Promise<RawApiResponse<JarvisEnvelope<PlatformOrg>>> {
    return this.requestRaw<JarvisEnvelope<PlatformOrg>>('PATCH', lockPath(id), { body });
  }
}
