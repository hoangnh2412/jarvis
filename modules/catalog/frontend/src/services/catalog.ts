import { catalogHttp } from '../http'
import type {
  CreateGroupInput,
  CreateItemInput,
  EffectiveCatalogGroup,
  EffectiveCatalogItem,
  OverrideItemInput,
  UpdateGroupInput,
  UpdateItemInput,
} from '../types'

const API = '/api/v1/catalogs'

// ── Query keys (for @tanstack/react-query consumers) ────────

export const catalogQueryKeys = {
  groups: ['catalogs', 'groups'] as const,
  items: (groupCode: string) => ['catalogs', 'items', groupCode] as const,
}

// ── Groups ──────────────────────────────────────────────────

export async function listGroups(): Promise<EffectiveCatalogGroup[]> {
  const payload = await catalogHttp.get<EffectiveCatalogGroup[]>(API)
  if (!Array.isArray(payload)) throw new Error('Catalog API không trả về danh sách groups.')
  return payload
}

export async function createGroup(data: CreateGroupInput): Promise<unknown> {
  return catalogHttp.post(API, data)
}

export async function updateGroup(code: string, data: UpdateGroupInput): Promise<unknown> {
  return catalogHttp.put(`${API}/${encodeURIComponent(code)}`, data)
}

// ── Items ───────────────────────────────────────────────────

export async function listItems(groupCode: string): Promise<EffectiveCatalogItem[]> {
  const payload = await catalogHttp.get<EffectiveCatalogItem[]>(
    `${API}/${encodeURIComponent(groupCode)}/items`,
  )
  if (!Array.isArray(payload)) throw new Error('Catalog API không trả về danh sách items.')
  return payload
}

export async function createItem(groupCode: string, data: CreateItemInput): Promise<unknown> {
  return catalogHttp.post(`${API}/${encodeURIComponent(groupCode)}/items`, data)
}

export async function updateItem(
  groupCode: string,
  code: string,
  data: UpdateItemInput,
): Promise<unknown> {
  return catalogHttp.put(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}`,
    data,
  )
}

export async function deleteItem(groupCode: string, code: string): Promise<void> {
  await catalogHttp.delete(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}`,
  )
}

// ── Item actions ────────────────────────────────────────────

export async function overrideItem(
  groupCode: string,
  code: string,
  data: OverrideItemInput,
): Promise<unknown> {
  return catalogHttp.post(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}/override`,
    data,
  )
}

export async function revertOverride(groupCode: string, code: string): Promise<void> {
  await catalogHttp.delete(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}/override`,
  )
}

export async function hideItem(groupCode: string, code: string): Promise<void> {
  await catalogHttp.post(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}/hide`,
  )
}

export async function deactivateItem(groupCode: string, code: string): Promise<void> {
  await catalogHttp.post(
    `${API}/${encodeURIComponent(groupCode)}/items/${encodeURIComponent(code)}/deactivate`,
  )
}
