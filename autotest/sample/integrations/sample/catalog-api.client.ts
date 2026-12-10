import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type { JarvisEnvelope } from '../contracts/models';
import type {
  EffectiveCatalogGroup,
  EffectiveCatalogItem,
  CreateGroupRequest,
  CreateItemRequest,
} from '../contracts/catalog-models';
import { unwrapData } from './envelope';

const BASE = '/api/v1/catalogs';

/**
 * Client cho Catalog API — `GET /catalogs` (groups), `GET /catalogs/{groupCode}/items` (items),
 * `POST /catalogs` (createGroup), `POST /catalogs/{groupCode}/items` (createItem).
 * Scope tự phân giải từ phiên: Platform admin → System, App → ambient tenant/org.
 */
export class CatalogApiClient extends ApiClient {
  // ── Groups ──────────────────────────────────────────────────────

  async listGroups(): Promise<EffectiveCatalogGroup[]> {
    const body = await this.get<JarvisEnvelope<EffectiveCatalogGroup[]>>(BASE);
    return unwrapData(body, BASE);
  }

  listGroupsRaw(
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<EffectiveCatalogGroup[]>>> {
    return this.requestRaw<JarvisEnvelope<EffectiveCatalogGroup[]>>('GET', BASE, { headers });
  }

  async createGroup(input: CreateGroupRequest): Promise<EffectiveCatalogGroup> {
    const body = await this.post<JarvisEnvelope<EffectiveCatalogGroup>>(BASE, { body: input });
    return unwrapData(body, BASE);
  }

  createGroupRaw(
    input: Partial<CreateGroupRequest>,
  ): Promise<RawApiResponse<JarvisEnvelope<EffectiveCatalogGroup>>> {
    return this.requestRaw<JarvisEnvelope<EffectiveCatalogGroup>>('POST', BASE, { body: input });
  }

  // ── Items ───────────────────────────────────────────────────────

  async listItems(groupCode: string): Promise<EffectiveCatalogItem[]> {
    const path = `${BASE}/${encodeURIComponent(groupCode)}/items`;
    const body = await this.get<JarvisEnvelope<EffectiveCatalogItem[]>>(path);
    return unwrapData(body, path);
  }

  listItemsRaw(
    groupCode: string,
    headers?: Record<string, string>,
  ): Promise<RawApiResponse<JarvisEnvelope<EffectiveCatalogItem[]>>> {
    const path = `${BASE}/${encodeURIComponent(groupCode)}/items`;
    return this.requestRaw<JarvisEnvelope<EffectiveCatalogItem[]>>('GET', path, { headers });
  }

  async createItem(groupCode: string, input: CreateItemRequest): Promise<EffectiveCatalogItem> {
    const path = `${BASE}/${encodeURIComponent(groupCode)}/items`;
    const body = await this.post<JarvisEnvelope<EffectiveCatalogItem>>(path, { body: input });
    return unwrapData(body, path);
  }

  createItemRaw(
    groupCode: string,
    input: Partial<CreateItemRequest>,
  ): Promise<RawApiResponse<JarvisEnvelope<EffectiveCatalogItem>>> {
    const path = `${BASE}/${encodeURIComponent(groupCode)}/items`;
    return this.requestRaw<JarvisEnvelope<EffectiveCatalogItem>>('POST', path, { body: input });
  }
}
