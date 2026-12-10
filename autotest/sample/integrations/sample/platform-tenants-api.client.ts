import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type {
  CatalogLockBody,
  CatalogLockLevel,
  CreateTenantBody,
  CreateTenantData,
  JarvisEnvelope,
  PlatformTenant,
} from '../contracts/models';
import { unwrapData } from './envelope';

export const PLATFORM_TENANTS_PATH = '/api/v1/platform/tenants';

const lockPath = (id: string) => `${PLATFORM_TENANTS_PATH}/${encodeURIComponent(id)}/lock`;

/** Catalog tenant trên Master — vùng Platform (ADR realm-scope-lock D1, D3, D4). Không có API xoá. */
export class PlatformTenantsApiClient extends ApiClient {
  async list(headers?: Record<string, string>): Promise<PlatformTenant[]> {
    const body = await this.get<JarvisEnvelope<PlatformTenant[]>>(PLATFORM_TENANTS_PATH, { headers });
    return body?.data ?? [];
  }

  listRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<PlatformTenant[]>>> {
    return this.requestRaw<JarvisEnvelope<PlatformTenant[]>>('GET', PLATFORM_TENANTS_PATH, { headers });
  }

  /** `POST /platform/tenants` — tạo kèm admin ban đầu (D3, DEC-ARC-009) → `{ tenant, initialAdmin }` khi host có provisioner. */
  async create(payload: CreateTenantBody): Promise<CreateTenantData> {
    const body = await this.post<JarvisEnvelope<CreateTenantData>>(PLATFORM_TENANTS_PATH, { body: payload });
    return unwrapData(body, PLATFORM_TENANTS_PATH);
  }

  /** Body tuỳ ý (kể cả thiếu `initialAdmin`) — để assert 400 98408. */
  createRaw(payload: Partial<CreateTenantBody>): Promise<RawApiResponse<JarvisEnvelope<CreateTenantData>>> {
    return this.requestRaw<JarvisEnvelope<CreateTenantData>>('POST', PLATFORM_TENANTS_PATH, { body: payload });
  }

  /** `PATCH /platform/tenants/{id}/lock` body `{ level }` → descriptor mới. */
  async setLock(id: string, level: CatalogLockLevel): Promise<PlatformTenant> {
    const body = await this.patch<JarvisEnvelope<PlatformTenant>>(lockPath(id), { body: { level } });
    return unwrapData(body, lockPath(id));
  }

  /** Body tuỳ ý (kể cả thiếu / sai `level`) — để assert 400. */
  setLockRaw(id: string, body: CatalogLockBody): Promise<RawApiResponse<JarvisEnvelope<PlatformTenant>>> {
    return this.requestRaw<JarvisEnvelope<PlatformTenant>>('PATCH', lockPath(id), { body });
  }
}
