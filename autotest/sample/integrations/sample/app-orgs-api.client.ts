import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type {
  AppOrg,
  CatalogLockBody,
  CatalogLockLevel,
  CreateOrgAppBody,
  CreateOrgData,
  JarvisEnvelope,
  UpdateOrgAppBody,
} from '../contracts/models';
import { unwrapData } from './envelope';

export const APP_ORGS_PATH = '/api/v1/app/orgs';

const lockPath = (id: string) => `${APP_ORGS_PATH}/${encodeURIComponent(id)}/lock`;

/**
 * Catalog Org cho site App — org của tenant đang làm việc.
 * Đọc: `GET /app/orgs` (SubtreeOrgTenantVisibility, ADR realm-scope-lock D2.1, D3).
 * Ghi (ORG-AC-026..034): `POST`, `PUT`, `PATCH lock` — quản trị tenant tự quản lý Org trong nhánh mình.
 */
export class AppOrgsApiClient extends ApiClient {
  async list(headers?: Record<string, string>): Promise<AppOrg[]> {
    const body = await this.get<JarvisEnvelope<AppOrg[]>>(APP_ORGS_PATH, { headers });
    return body?.data ?? [];
  }

  listRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<AppOrg[]>>> {
    return this.requestRaw<JarvisEnvelope<AppOrg[]>>('GET', APP_ORGS_PATH, { headers });
  }

  /** `POST /app/orgs` — ORG-AC-026: tạo Org trong ambient tenant, kèm admin ban đầu. */
  async create(payload: CreateOrgAppBody): Promise<CreateOrgData> {
    const body = await this.post<JarvisEnvelope<CreateOrgData>>(APP_ORGS_PATH, { body: payload });
    return unwrapData(body, APP_ORGS_PATH);
  }

  /**
   * Body tuỳ ý — để assert lỗi (thiếu admin → 400 98308, v.v.).
   * `headers` tuỳ chọn — để gửi `X-Tenant-Id`/`X-Org-Id` ngoài phiên (ORG-AC-027: middleware D2 TH2 chặn ngoài nhánh).
   */
  createRaw(
    payload: Partial<CreateOrgAppBody>,
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<CreateOrgData>>> {
    return this.requestRaw<JarvisEnvelope<CreateOrgData>>('POST', APP_ORGS_PATH, { body: payload, headers });
  }

  /** `PUT /app/orgs/{id}` — ORG-AC-029: sửa tên Org. */
  async update(id: string, payload: UpdateOrgAppBody): Promise<AppOrg> {
    const body = await this.put<JarvisEnvelope<AppOrg>>(`${APP_ORGS_PATH}/${encodeURIComponent(id)}`, {
      body: payload,
    });
    return unwrapData(body, `${APP_ORGS_PATH}/${id}`);
  }

  /** Body tuỳ ý — để assert lỗi. `headers` tuỳ chọn, giống `createRaw`. */
  updateRaw(
    id: string,
    payload: Partial<UpdateOrgAppBody>,
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<AppOrg>>> {
    return this.requestRaw<JarvisEnvelope<AppOrg>>('PUT', `${APP_ORGS_PATH}/${encodeURIComponent(id)}`, {
      body: payload,
      headers,
    });
  }

  /** `PATCH /app/orgs/{id}/lock` body `{ level }` — ORG-AC-031..033. */
  async setLock(id: string, level: CatalogLockLevel): Promise<AppOrg> {
    const body = await this.patch<JarvisEnvelope<AppOrg>>(lockPath(id), { body: { level } });
    return unwrapData(body, lockPath(id));
  }

  /** Body tuỳ ý — để assert lỗi (thiếu/sai level → 400). `headers` tuỳ chọn, giống `createRaw`. */
  setLockRaw(
    id: string,
    body: CatalogLockBody,
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<AppOrg>>> {
    return this.requestRaw<JarvisEnvelope<AppOrg>>('PATCH', lockPath(id), { body, headers });
  }
}
