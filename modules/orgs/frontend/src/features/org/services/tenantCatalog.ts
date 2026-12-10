import { unwrapOrgBody } from '../utils/apiData'
import { orgHttp } from './org'

export type OrgTenantOption = {
  id: string
  code: string
  name: string
}

function mapTenant(raw: Record<string, unknown>): OrgTenantOption {
  return {
    id: String(raw.id ?? raw.Id ?? ''),
    code: String(raw.code ?? raw.Code ?? ''),
    name: String(raw.name ?? raw.Name ?? ''),
  }
}

/** Danh sách tenant catalog (shell Platform) — phục vụ chọn tenant khi CRUD org. */
export async function callListOrgTenantCatalog(): Promise<OrgTenantOption[]> {
  const response = await orgHttp.get<unknown>('v1/platform/tenants')
  const list = unwrapOrgBody<unknown>(response.data, 'Không tải được danh sách tenant')
  const rows = Array.isArray(list) ? list : []
  return rows
    .filter((row): row is Record<string, unknown> => Boolean(row) && typeof row === 'object')
    .map(mapTenant)
    .filter((tenant) => tenant.id)
}
